/* Runs in an isolated account WebView owned by a bound background service.
 * Authentication stays in that profile; no token or cookies cross the bridge. */
(function(root){'use strict';
const allowed=new Set(['season_list','battle_seasonsummary','battle_list','roles','role_list','battle_detail1v1','battle_detail2v2']);
const active=new Map(),regions={'zh-CN':'XZY','zh-Hans':'XZY','zh-HK':'XZYGAT','zh-Hant':'XZYGAT','zh-TW':'XZYGAT',en:'XZYSteam','en-US':'XZYSteam',ja:'XZYJP'};
const canonical=g=>g==='XZYTW'?'XZYGAT':g;
function identity(){let u={};try{u=JSON.parse(localStorage.getItem('userInfo')||'{}');}catch{}
return {uid:String(localStorage.getItem('selected_role_id')||u.role_id||''),game:regions[localStorage.getItem('xzy_select_lang')||localStorage.getItem('i18nextLng')||'zh-CN']||'XZY'};}
function same(expected){const current=identity();return current.uid===String(expected.Uid)&&canonical(current.game)===canonical(expected.GameCode);}
function deliver(id,status,kind,text){text=String(text||'');const size=24000,total=Math.max(1,Math.ceil(text.length/size));for(let i=0;i<total;i++)OfficialTransport.result(id,status,kind,text.slice(i*size,(i+1)*size),i,total);}
async function request(spec){const id=spec.Id;let controller;
try{
 if(!allowed.has(spec.Endpoint)||!same(spec.Expected)){deliver(id,0,'scope','');return;}
 const token=localStorage.getItem('token');if(!token){deliver(id,0,'login','');return;}
 if(spec.Query.role_id!=null&&String(spec.Query.role_id)!==String(spec.Expected.Uid)){deliver(id,0,'scope','');return;}
 const url=new URL('/mini-game/xzy/battle-record/'+spec.Endpoint,'https://xzy.shengtiangames.com');
 for(const [key,value] of Object.entries(spec.Query))if(value!=null)url.searchParams.set(key,String(value));
 controller=new AbortController();active.set(id,controller);
 const response=await fetch(url.href,{method:'GET',credentials:'same-origin',redirect:'error',headers:{token,lang:spec.Expected.Lang||'zh-cn','game-code':canonical(spec.Endpoint.startsWith('battle_detail')||spec.Endpoint==='season_list'?spec.Expected.UiGameCode:spec.Expected.GameCode),Accept:'application/json, text/plain, */*'},signal:controller.signal});
 const text=await response.text();if(!same(spec.Expected)){deliver(id,0,'scope','');return;}
 if(text.length>8*1024*1024){deliver(id,response.status,'size','');return;}
 // Error bodies may echo credentials or identifiers; only return their numeric code.
 if(!response.ok){let code=-1;try{code=Number(JSON.parse(text).code);}catch{}deliver(id,response.status,'http',JSON.stringify({code:Number.isFinite(code)?code:-1}));return;}
 deliver(id,response.status,'response',text);
}catch(e){deliver(id,0,e&&e.name==='AbortError'?'cancelled':'network','');}finally{active.delete(id);}}
root.OfficialBrowserTransport={request,cancel(id){const c=active.get(id);if(c)c.abort();},cancelAll(){for(const c of active.values())c.abort();active.clear();}};
})(window);
