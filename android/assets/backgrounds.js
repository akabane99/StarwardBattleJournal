/* Local artwork and one private custom image; independent of match archives. */
(function(root){'use strict';
const choices=[["babel","BABLE"],["nova","NOVA"],["aods","AODS"],["united-cities","THE UNITED CITIES"],["caesari","CAESARI"],["eden","EDEN"],["dongzhou","DONGZHOU"],["izumo","IZUMO"],["war-machine","WAR MACHINE"]],box=document.getElementById('backgroundChoice'),preview=document.getElementById('backgroundPreview');
preview.alt='背景预览';
const ids=new Set([...choices.map(x=>x[0]),'custom']);let serial=0,importBusy=false;
function normalize(id){return ids.has(id)?id:'none';}
function theme(){return document.documentElement.dataset.theme==='dark'||(!document.documentElement.dataset.theme&&typeof Android.getColorTheme==='function'&&Android.getColorTheme()==='dark')?'dark':'light';}
function path(id,color){id=normalize(id);if(id==='custom')return typeof Android.getCustomBackgroundUrl==='function'?Android.getCustomBackgroundUrl():'';return id==='none'?'':'backgrounds/'+(color==='dark'?'':'light/')+id+'.webp';}
function set(id,persist){id=normalize(id);const ticket=++serial;box.value=id;document.documentElement.dataset.background=id;preview.hidden=id==='none';preview.removeAttribute('src');document.documentElement.style.removeProperty('--faction-background');
 if(persist&&typeof Android.setBackgroundImage==='function')Android.setBackgroundImage(id);
 if(id==='none')return;
 const color=theme();
 function load(url,fallback){if(!url){set('none',true);root.nativeStatus&&root.nativeStatus('背景图片无法读取，已使用默认背景。');return;}const img=new Image();img.onload=()=>{if(ticket!==serial)return;document.documentElement.style.setProperty('--faction-background','url("'+url+'")');preview.src=url;if(fallback&&root.nativeStatus)root.nativeStatus('浅色背景暂不可用，已使用同名深色背景。');};img.onerror=()=>{if(ticket!==serial)return;if(id!=='custom'&&color==='light'&&!fallback){load(path(id,'dark'),true);return;}set('none',true);root.nativeStatus&&root.nativeStatus('背景图片无法读取，已使用默认背景。');};img.src=url;}
 load(path(id,color),false);
}
box.appendChild(new Option('无背景','none'));for(const [id,name] of choices)box.appendChild(new Option(name,id));
box.appendChild(new Option('自定义背景','custom'));
const choose=document.getElementById('chooseBackground'),crop=document.getElementById('cropBackground'),notice=document.getElementById('backgroundImportStatus');
function cropAvailable(){crop.disabled=importBusy||!path('custom',theme());}
function busy(value){importBusy=value;box.disabled=choose.disabled=value;cropAvailable();}
function message(text){notice.textContent=text;}
function pick(){if(importBusy)return;if(typeof Android.chooseCustomBackground!=='function'){message('此版本不支持自定义背景，请更新应用。');return;}busy(true);message('请选择背景图片。');try{Android.chooseCustomBackground();}catch(e){busy(false);message('背景导入失败，原背景保留：'+e.message);}}
choose.onclick=pick;
crop.onclick=()=>{if(importBusy||crop.disabled)return;if(typeof Android.editCustomBackground!=='function'){message('此版本不支持自定义背景，请更新应用。');return;}busy(true);try{Android.editCustomBackground();}catch(e){busy(false);message('背景导入失败，原背景保留：'+e.message);}};
root.customBackgroundProcessing=()=>{busy(true);message('正在处理背景图片…');};
root.customBackgroundImported=(success,text)=>{busy(false);if(success)set('custom',true);cropAvailable();message(text|| (success?'自定义背景已保存并启用。':'已取消选择背景图片。'));};
box.onchange=()=>{if(box.value==='custom'&&!path('custom',theme())){box.value=document.documentElement.dataset.background||'none';pick();return;}set(box.value,true);};set(typeof Android.getBackgroundImage==='function'?Android.getBackgroundImage():'babel',false);
cropAvailable();root.Backgrounds={set,normalize,choices,path,refresh:()=>{set(box.value,false);cropAvailable();}};
})(window);
