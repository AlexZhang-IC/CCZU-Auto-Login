// Scriptable · CCZU Auto Login. 快捷指令传入 SSID|IPv4。
const networks=["CCZU-STU","CCZU"]
const operators=["中国移动","中国电信","中国联通"]
const base="http://172.22.201.11/api/v1/"
function key(net) {
  if(!networks.includes(net)) throw Error()
  return net==="CCZU-STU"?"cczu.telecom.v1":"cczu.campus.v3"
}
async function pick(title,options) {
  const a=new Alert()
  a.title=title
  for(const option of options) a.addAction(option)
  a.addCancelAction("取消")
  return options[await a.presentSheet()]
}
async function setup() {
  const net=await pick("选择要配置的校园网",networks)
  if(!net) return
  const vault=key(net)
  const existing=Keychain.contains(vault)
  if(net==="CCZU") {
    const a=new Alert()
    a.title="CCZU · 统一身份认证"
    a.message="仅在可信校园网启用。学校 172.16.1.52:801 的 HTTP 登录会把账号和密码明文放入请求地址，可能被网络设备或服务器记录。请先在学校页面阅读并完成适用的用户协议。"
    a.addTextField("一网通办账号")
    a.addSecureTextField("密码")
    a.addAction("了解风险并保存至钥匙串")
    if(existing) a.addDestructiveAction("清除 CCZU 配置")
    if(Keychain.contains("cczu.campus.v2")) a.addDestructiveAction("删除停用的旧版配置")
    a.addCancelAction("取消")
    const pick=await a.presentAlert()
    if(pick===0) {
      const u=a.textFieldValue(0).trim(),p=a.textFieldValue(1)
      if(u && p && u.length<=30 && p.length<=30) Keychain.set(vault,JSON.stringify([u,p]))
      else {
        const tip=new Alert()
        tip.title="未保存"
        tip.message="同时填写账号和密码，每项最多 30 个字符。"
        tip.addAction("知道了")
        await tip.presentAlert()
      }
    } else if(pick===1 && existing) Keychain.remove(vault)
    else if(pick===(existing?2:1) && Keychain.contains("cczu.campus.v2")) Keychain.remove("cczu.campus.v2")
    return
  }
  const choice=await pick(net,existing?[...operators,"清除此网络配置"]:operators)
  if(!choice) return
  const a=new Alert()
  if(!operators.includes(choice)) {
    a.title="清除 "+net+" 的凭据和运营商？"
    a.addDestructiveAction("清除")
    a.addCancelAction("取消")
    if(await a.presentAlert()===0) Keychain.remove(vault)
    return
  }
  a.title=net+" · "+choice
  a.message="请确认学校门户是 http://172.22.201.11，密码将明文传输。"+(existing?"仅改运营商时两栏均留空。":"")
  a.addTextField("账号")
  a.addSecureTextField("密码")
  a.addAction("已核对地址，保存至钥匙串")
  a.addCancelAction("取消")
  if(await a.presentAlert()!==0) return
  let u=a.textFieldValue(0).trim(), p=a.textFieldValue(1)
  if(existing && !u && !p) [u,p]=JSON.parse(Keychain.get(vault))
  if(u && p) Keychain.set(vault,JSON.stringify([u,p,choice]))
}
// 保留 ASCII 协议字段和 GBK 运营商名称。其他中文不展示或记录。
function decode(bytes) {
  try {
    return decodeURIComponent(bytes.map(b => "%" + b.toString(16).padStart(2,"0")).join(""))
  } catch (_) {
    let s = ""
    const table = {54992:"中",47610:"国",46567:"电",53445:"信",53958:"移",46767:"动",49578:"联",52648:"通"}
    for (let i=0; i<bytes.length; i++) {
      const b=bytes[i]
      s += b<128 ? String.fromCharCode(b) : (table[b*256+bytes[++i]] || "?")
    }
    return s
  }
}
async function api(path, body) {
  const r = new Request(base+path)
  r.timeoutInterval=6
  r.onRedirect=()=>null
  if(body) {
    r.method="POST"
    r.headers={"Content-Type":"application/json;charset=gbk","Access-Control-Allow-Origin":"*"}
    r.body=JSON.stringify(body)
  }
  const data=await r.load()
  if(r.response.statusCode!==200 || data.length>65536) throw Error()
  return JSON.parse(decode(data.getBytes()))
}
async function internet() {
  try {
    const r=new Request("https://www.apple.com/library/test/success.html")
    r.timeoutInterval=4
    r.onRedirect=()=>null
    return (await r.loadString()).trim()==="<HTML><HEAD><TITLE>Success</TITLE></HEAD><BODY>Success</BODY></HTML>" && r.response.statusCode===200
  } catch (_) { return false }
}
// CCZU. The only permitted destinations for requests containing portal data are fixed here.
const campusRoot="http://172.16.1.52/"
const campusApi="http://172.16.1.52:801/eportal/"
async function campusGet(url) {
  if(!url.startsWith(campusRoot) && !url.startsWith(campusApi)) throw Error()
  const r=new Request(url)
  r.onRedirect=()=>null
  r.timeoutInterval=6
  r.headers={"Cache-Control":"no-store, no-cache","Pragma":"no-cache","Referer":campusRoot}
  const b=(await r.load()).getBytes()
  if(r.response.statusCode!==200 || b.length>262144) throw Error()
  // Only ASCII field names and values are used. Do not evaluate assets.
  let text=""
  for(let i=0;i<b.length;i+=4096) text+=String.fromCharCode(...b.slice(i,i+4096))
  return text
}
async function campusInternet() {
  for(const url of ["https://www.baidu.com/","https://example.com/"]) {
    try {
      const r=new Request(url)
      r.onRedirect=()=>null
      r.timeoutInterval=4
      const html=await r.loadString()
      if(r.response.statusCode===200 && html.length>128 && /<html/i.test(html)) return true
    } catch (_) {}
  }
  return false
}
function terminalType() {
  if(!Device.isPad()) return 2
  return Device.isInPortrait() || Device.isInPortraitUpsideDown()?4:3
}
async function runCampus(ip) {
  const vault=key("CCZU")
  const zero="000000000000"
  const fail="CCZU 页面或配置有变化，请在学校门户手动登录"
  if(!Keychain.contains(vault)) return "请先在 Scriptable 内配置 CCZU"
  let n=1000
  async function jsonp(path,params,version="4.X") {
    const cb="dr"+(++n)
    const fields=Object.keys(params).map(k=>"&"+k+"="+encodeURIComponent(params[k])).join("")
    const raw=await campusGet(path+"?callback="+cb+fields+"&jsVersion="+version+"&v="+(500+Math.floor(Math.random()*10000))+"&lang=zh")
    const m=raw.trim().match(/^(dr\d+)\s*\(\s*(\{[\s\S]*\})\s*\)\s*;?$/)
    if(!m || m[1]!==cb) throw Error()
    return JSON.parse(m[2])
  }
  async function status() {
    const s=await jsonp(campusRoot+"drcom/chkstatus",{})
    if((s.v46ip && s.v46ip!==ip) || (s.ss5 && s.ss5!==ip)) throw Error()
    if(String(s.result)==="1") return {on:true}
    if(String(s.result)!=="0" || (s.v46ip!==ip && s.ss5!==ip)) throw Error()
    return {on:false,mac:s.ss4}
  }
  const first=await status()
  if(first.on) return await campusInternet()?"CCZU 已在线":"CCZU 已认证，外网未确认"
  if(await campusInternet()) return "CCZU 外网可用，已跳过认证"
  const page=await campusGet(campusRoot)
  function field(key) {
    const m=page.match(new RegExp("(?:^|[;\\s])"+key+"\\s*=\\s*['\"]?([0-9a-zA-Z.:-]{1,64})['\"]?\\s*;"))
    return m?m[1]:""
  }
  const vlan=field("vlanid"), ver=page.match(/\bfileVersion\s*=\s*['"]?(\d{8,18})\b/)
  if((field("v46ip")||field("ss5"))!==ip || (field("ss5") && field("ss5")!==ip) ||
     field("v4serip")!=="172.16.1.52" || !/^\d{1,5}$/.test(vlan) || !ver || !page.includes("a41.js")) return fail
  let mac=field("ss4").replace(/[:-]/g,"")
  if(!/^[0-9a-f]{12}$/i.test(mac)) return fail
  const cfg=await jsonp(campusApi+"portal/page/loadConfig",{
    program_index:"",wlan_vlan_id:vlan,wlan_user_ip:Data.fromString(ip).toBase64String(),
    wlan_user_ipv6:"",wlan_user_ssid:"",wlan_user_areaid:"",wlan_ac_ip:"",wlan_ap_mac:zero,gw_id:zero
  })
  const d=cfg.data
  if(String(cfg.code)!=="1" || !d || d.page_style!=="campus" || String(d.login_method)!=="1" || d.account_suffix) return fail
  for(const k of ["account_prefix","en_md5","password_cut","check_online_method","enable_alias","enable_r3","ipv6_state"])
    if(String(d[k])!=="0") return fail
  for(const id of [d.program_index,d.page_index]) if(typeof id!=="string" || !/^[a-zA-Z0-9_-]{1,64}$/.test(id)) return fail
  const type=terminalType()
  const suffix="?v=_"+ver[1]
  const kind=type===2?"mobile":type===3?"hipad":"vipad"
  const template=await campusGet(campusApi+"extern/"+d.program_index+"/"+d.page_index+"/"+kind+".js"+suffix)
  const form=template.match(/<form\b[^>]*\bname="f1"[^>]*>([\s\S]*?)<\/form>/)
  if(!form || !form[1].includes('name="DDDDD"') || !form[1].includes('name="upass"') ||
    !form[1].includes("ee(1)") || /name="(?:ISP_select|ISP_radio|checkIOMode)"/.test(form[1])) return fail
  for(const input of form[1].match(/<input\b[^>]+>/g)||[]) {
    if(input.includes('name="captcha"') && !/display\s*:\s*none\b/.test(input)) return fail
    if(input.includes('name="C1"') && !/\bchecked\b/.test(input)) return fail
  }
  const script=await campusGet(campusRoot+"a40.js"+suffix)
  if(!script.includes("jsVersion='4.2.1'") || !script.includes("login.login_portal=") ||
     !script.includes("page.portal_api)+'login'")) return fail
  if(await campusInternet()) return "CCZU 外网可用，已跳过认证"
  const s=await status()
  if(s.on) return "CCZU 已自动上线"
  if((mac===zero || mac==="111111111111") && s.mac) mac=s.mac
  if(!/^[0-9a-f]{12}$/i.test(mac)) return fail
  const pair=JSON.parse(Keychain.get(vault))
  if(pair.length!==2 || !pair[0] || !pair[1]) return "请重新设置 CCZU"
  const r=await jsonp(campusApi+"portal/login",{
    login_method:1,user_account:pair[0],user_password:pair[1],wlan_user_ip:ip,wlan_user_ipv6:"",
    wlan_user_mac:mac,wlan_ac_ip:"",wlan_ac_name:"",terminal_type:type,lang:"zh-cn"
  },"4.2.1")
  if(!["1","ok"].includes(String(r.result))) return "CCZU 认证被拒，请在学校门户检查"
  const connected=await campusInternet()
  const after=await status()
  if(after.on) return connected?"CCZU 认证成功，外网正常":"CCZU 已认证，外网未确认"
  return connected?"CCZU 外网可用，门户显示离线":"请稍后再检查 CCZU 状态"
}
async function run(input) {
  const parts=String(input).split("|")
  const ip=parts[1]
  if(parts.length!==2 || !networks.includes(parts[0]) || !/^\d{1,3}(\.\d{1,3}){3}$/.test(ip)) return "已跳过，请检查 Wi-Fi 名称和 IPv4"
  if(parts[0]==="CCZU") return await runCampus(ip)
  const vault=key(parts[0])
  if(!Keychain.contains(vault)) return "请先在 Scriptable 内配置 "+parts[0]
  async function match() {
    const info=await api("ip")
    return info.code===200 && info.data===ip
  }
  async function state() {
    const s=await api("pre_login",{getuseronlinestate:"on_or_off",user_ipadress:ip})
    if(s.code!==200 || !s.data || (s.data.usripadd && s.data.usripadd!==ip)) throw Error()
    return s.data.useronlinestate
  }
  if(!await match()) return "IP 不符，已停止"
  const online=await state()
  if(online==="on") return await internet()?"已在线":"门户在线，外网未确认"
  if(online!=="off" || await internet()) return "状态不一致，已停止"
  const profile=JSON.parse(Keychain.get(vault))
  if(profile.length===2 && parts[0]==="CCZU-STU") profile.push("中国电信")
  const [username,password,choice]=profile
  if(!username || !password || !operators.includes(choice)) return "请重新设置此网络"
  async function login(channel,pagesign) {
    if(!await match()) throw Error()
    return api("login",{username,password,ifautologin:"0",channel,pagesign,usripadd:ip})
  }
  const first=await login("_GET","firstauth")
  if(first.code!==200 || !first.data) return "认证未通过，请检查门户"
  const list=first.data.channels
  if(list && !Array.isArray(list)) return "运营商格式异常"
  if(list && list.length) {
    const matches=list.filter(c=>[choice,choice.slice(2)].includes(String(c.name).trim()))
    if(matches.length!==1) return "无法唯一确定所选运营商"
    const id=matches[0].id
    if(!["string","number"].includes(typeof id) || !/^[a-zA-Z0-9_-]{1,64}$/.test(String(id)) || /^0+$/.test(String(id)) || id==="_GET") return "运营商选项异常"
    if((await login(id,"secondauth")).code!==200) return "运营商认证未通过"
  }
  if(await state()!=="on") return "等待门户更新，请稍后检查"
  return await internet()?"认证成功，外网正常":"已认证，外网未确认"
}
try {
  if(config.runsInApp && args.shortcutParameter==null) await setup()
  else Script.setShortcutOutput(await run(args.shortcutParameter))
} catch (_) { Script.setShortcutOutput("未能完成，请检查网络、权限和认证页") }
Script.complete()
