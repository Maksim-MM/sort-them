// node cdp.js port url rate mobile outprefix shotTimes(ms,comma)
const [,,port,url,rate,mobile,out,times]=process.argv;const fs=require("fs");const sl=t=>new Promise(r=>setTimeout(r,t));
(async()=>{let t;for(let i=0;i<50&&!t;i++){try{t=(await(await fetch(`http://127.0.0.1:${port}/json`)).json()).find(x=>x.type=="page")}catch{}if(!t)await sl(100)}
const ws=new WebSocket(t.webSocketDebuggerUrl);await new Promise(r=>ws.onopen=r);let id=0;const w={};ws.onmessage=m=>{m=JSON.parse(m.data);if(w[m.id]){w[m.id](m.result||m.error);delete w[m.id]}};
const c=(method,params={})=>new Promise(r=>{w[++id]=r;ws.send(JSON.stringify({id,method,params}))});
if(mobile=="1"){await c("Emulation.setUserAgentOverride",{userAgent:"Mozilla/5.0 (Linux; Android 14; Pixel 7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36",platform:"Android"});await c("Emulation.setDeviceMetricsOverride",{width:844,height:390,deviceScaleFactor:2,mobile:true});await c("Emulation.setTouchEmulationEnabled",{enabled:true})}
if(+rate>1)await c("Emulation.setCPUThrottlingRate",{rate:+rate});
await c("Page.navigate",{url});const t0=Date.now();
for(const s of (times||"").split(",").filter(Boolean).map(Number)){await sl(Math.max(0,s-(Date.now()-t0)));const r=await c("Page.captureScreenshot",{format:"jpeg",quality:70});if(r.data)fs.writeFileSync(`${out}_${s}.jpg`,Buffer.from(r.data,"base64"))}
await sl(120000)})()
