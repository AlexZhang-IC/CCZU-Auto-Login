package app.cczuautologin.mobile;

import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.util.Arrays;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;
import org.json.JSONArray;

final class Vault {
    private final SharedPreferences prefs;
    Vault(Context context) { prefs=context.getSharedPreferences("profiles",Context.MODE_PRIVATE); }
    boolean has(String name) { return prefs.contains(name); }

    private SecretKey key(String name,boolean create) throws Exception {
        String alias="cczu-auto-login/"+name;
        KeyStore store=KeyStore.getInstance("AndroidKeyStore");
        store.load(null);
        if(store.containsAlias(alias)) return (SecretKey)store.getKey(alias,null);
        if(!create) throw new IllegalStateException();
        KeyGenerator gen=KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES,"AndroidKeyStore");
        gen.init(new KeyGenParameterSpec.Builder(alias,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
            .setKeySize(256).build());
        return gen.generateKey();
    }
    void save(String name,String user,String pass,String isp) throws Exception {
        if(!Portal.allowed(name) || user.isEmpty() || pass.isEmpty()) throw new IllegalArgumentException();
        Cipher c=Cipher.getInstance("AES/GCM/NoPadding");
        c.init(Cipher.ENCRYPT_MODE,key(name,true));
        c.updateAAD(name.getBytes(StandardCharsets.UTF_8));
        byte[] plain=new JSONArray().put(user).put(pass).put(isp).toString().getBytes(StandardCharsets.UTF_8);
        try {
            String encrypted=Base64.encodeToString(c.getIV(),Base64.NO_WRAP)+"."+
                Base64.encodeToString(c.doFinal(plain),Base64.NO_WRAP);
            if(!prefs.edit().putString(name,encrypted).remove("attempt-"+name).commit()) throw new IllegalStateException();
        } finally { Arrays.fill(plain,(byte)0); }
    }
    String[] read(String name) throws Exception {
        if(!has(name)) return null;
        String[] parts=prefs.getString(name,"").split("[.]");
        Cipher c=Cipher.getInstance("AES/GCM/NoPadding");
        c.init(Cipher.DECRYPT_MODE,key(name,false),new GCMParameterSpec(128,Base64.decode(parts[0],Base64.NO_WRAP)));
        c.updateAAD(name.getBytes(StandardCharsets.UTF_8));
        byte[] plain=c.doFinal(Base64.decode(parts[1],Base64.NO_WRAP));
        try {
            JSONArray a=new JSONArray(new String(plain,StandardCharsets.UTF_8));
            return new String[]{a.getString(0),a.getString(1),a.getString(2)};
        } finally { Arrays.fill(plain,(byte)0); }
    }
    void clear(String name) throws Exception {
        if(!prefs.edit().remove(name).remove("attempt-"+name).commit()) throw new IllegalStateException();
        KeyStore store=KeyStore.getInstance("AndroidKeyStore");
        store.load(null);
        store.deleteEntry("cczu-auto-login/"+name);
    }
    boolean startAttempt(String name) {
        long last=prefs.getLong("attempt-"+name,0), now=System.currentTimeMillis();
        if(now>=last && now-last<120000L) return false;
        return prefs.edit().putLong("attempt-"+name,now).commit();
    }
}