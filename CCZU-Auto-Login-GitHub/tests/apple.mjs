// node tests/apple.mjs (Node.js 18+)
import {readFileSync} from 'node:fs'
const src=readFileSync(new URL('../apple/CCZU.js',import.meta.url),'utf8').replace(/\r\n/g,'\n')
const AsyncFunction=Object.getPrototypeOf(async()=>{}).constructor
const cases=async function(){
let n=0
let mockState="off"
let carrier=decode([214,208,185,250,181,231,208,197])
if(carrier!=="中国电信") throw Error("GBK")
const mobile=decode([214,208,185,250,210,198,182,175])
if(mobile!=="中国移动") throw Error("GBK")
const unicom=decode([214,208,185,250,193,170,205,168])
if(unicom!=="中国联通") throw Error("GBK")
let calls=0
api=async(path,b)=>{
 calls++
 if(path==="ip")return {code:200,data:"192.0.2.10"}
 if(path==="pre_login")return {code:200,data:{useronlinestate:mockState}}
 n++
 if(b.pagesign==="firstauth" && b.channel==="_GET")return {code:200,data:{channels:[{name:carrier,id:"demo"},{name:mobile,id:5},{name:"联通",id:"uni"}]}}
 if(b.pagesign!=="secondauth" || b.channel!==(b.username==="student2"?5:b.username==="student3"?"uni":"demo"))throw Error()
 mockState="on"
 return {code:200}
}
internet=async()=>mockState==="on"
const Keychain={contains:k=>k==="cczu.telecom.v1",get:k=>JSON.stringify(k==="cczu.telecom.v1"?["demo","fixture"]:["campus","fixture",mobile])}
const input="CCZU-STU|192.0.2.10"
const res=[await run("other|192.0.2.10"),await run("CCZU-STU|192.0.2.9"),await run(input),await run(input)]
if(n!==2 || !res[2].includes("认证成功") || res[3]!=="已在线") throw Error()
mockState="off"
const campus="CCZU|192.0.2.10"
const before=calls
if(!(await run(campus)).includes("配置") || calls!==before) throw Error("campus isolation")
Keychain.contains=()=>true
for (const [user,op] of [["student2",mobile],["student3",unicom]]) {
  mockState="off"
  Keychain.get=()=>JSON.stringify([user,"fixture",op])
  const result=await run(input)
  if(!result.includes("认证成功")) throw Error(op)
  res.push(result)
}
if(n!==6) throw Error()
let connected=true, state=0, submitted=0, type=2, challenge=false, switched=false
const Data={fromString:()=>({toBase64String:()=>"MTkyLjAuMi4xMA=="})}
const Device={isPad:()=>type>2,isInPortrait:()=>type===4,isInPortraitUpsideDown:()=>false}
Keychain.get=k=>{
  if(k!=="cczu.campus.v3") throw Error("wrong key")
  return JSON.stringify(["demo+user","fixture&? #"])
}
campusInternet=async()=>connected
campusGet=async url=>{
  if(url===campusRoot) return "v46ip='192.0.2.10'; ss5=\"192.0.2.10\"; ss4=\"000000000000\"; vlanid='0'; v4serip='172.16.1.52'; fileVersion=1693743551921; a41.js"
  if(url.startsWith(campusRoot+"a40.js?")) return "jsVersion='4.2.1';login.login_portal=function(){(page.portal_api)+'login'}"
  if(url.startsWith(campusApi+"extern/fixture/demo/")) {
    if(!url.includes(["","","mobile","hipad","vipad"][type]+".js?")) throw Error("wrong template")
    return '<form name="f1"><input name="DDDDD"><input name="upass"><input name="captcha" style="display:'+(challenge?"block":"none")+'"><button onclick="ee(1)"></button></form>'
  }
  const cb=url.match(/callback=(dr\d+)/)[1]
  let payload
  if(url.startsWith(campusRoot+"drcom/chkstatus?")) {
    payload={result:state,v46ip:switched?"192.0.2.20":"192.0.2.10",ss4:"020000000001"}
  } else if(url.startsWith(campusApi+"portal/page/loadConfig?")) {
    payload={code:1,data:{page_style:"campus",login_method:"1",account_prefix:"0",account_suffix:"",enable_alias:"0",
      password_cut:0,en_md5:0,check_online_method:0,enable_r3:0,ipv6_state:0,program_index:"fixture",page_index:"demo"}}
  } else if(url.startsWith(campusApi+"portal/login?")) {
    if(!url.includes("user_account=demo%2Buser&user_password=fixture%26%3F%20%23&") ||
       !url.includes("terminal_type="+type+"&") || !url.includes("wlan_user_mac=020000000001&") ||
       url.includes("channel") || !url.includes("jsVersion=4.2.1&")) throw Error("unexpected fields")
    submitted++
    connected=true
    state=1
    payload={result:"ok"}
  } else throw Error("unknown endpoint")
  return cb+"("+JSON.stringify(payload)+");"
}
if(!(await run(campus)).includes("跳过") || submitted) throw Error("reachable")
connected=false
challenge=true
if(!(await run(campus)).includes("手动") || submitted) throw Error("captcha")
challenge=false
switched=true
let caught=false
try { await run(campus) } catch(_) { caught=true }
if(!caught || submitted) throw Error("ip mismatch")
switched=false
for(type of [2,3,4]){
  connected=false
  state=0
  const msg=await run(campus)
  if(!msg.includes("认证成功") || !(await run(campus)).includes("已在线")) throw Error("campus")
  res.push(msg)
}
if(submitted!==3 || n!==6) throw Error("wrong count")
return res
}
const body=cases.toString()
const test=new AsyncFunction(src.slice(0,src.lastIndexOf("\ntry {"))+"\n"+body.slice(body.indexOf("{")+1,-1))
console.log(await test())
