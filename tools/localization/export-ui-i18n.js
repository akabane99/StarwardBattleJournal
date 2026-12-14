(function(root){'use strict';
const texts={};
const language=typeof root.XzyExport?.getLanguage==='function'?root.XzyExport.getLanguage():root.__xzyUiLanguage||'zh';
const escape=s=>s.replace(/[.*+?^$()|[\]\\{}]/g,'\\$&'),keys=Object.keys(texts).filter(k=>k.length>1||'场胜负份页'.includes(k)).sort((a,b)=>b.length-a.length),tokens=new RegExp(keys.map(escape).join('|'),'g'),original=new WeakMap();
function t(value){value=String(value??'');if(language!=='ja')return value;if(texts[value]!=null)return texts[value];const trim=value.trim();if(texts[trim]!=null)return value.slice(0,value.indexOf(trim))+texts[trim]+value.slice(value.indexOf(trim)+trim.length);return value.replace(tokens,k=>texts[k]);}
let observer,pending=false,box;function apply(){if(!box)return;if(observer)observer.disconnect();const walk=document.createTreeWalker(box,NodeFilter.SHOW_TEXT);let node;while(node=walk.nextNode()){if(node.parentElement?.closest('script,style,[data-i18n-skip]'))continue;const prev=original.get(node),source=prev&&prev.translated===node.nodeValue?prev.source:node.nodeValue,out=t(source);original.set(node,{source,translated:out});if(node.nodeValue!==out)node.nodeValue=out;}observer.observe(box,{subtree:true,childList:true,characterData:true});}
function attach(){const current=document.getElementById('xzy-season-export-progress');if(current===box)return;if(observer)observer.disconnect();box=current;if(!box)return;observer=new MutationObserver(()=>{if(pending)return;pending=true;requestAnimationFrame(()=>{pending=false;apply();});});apply();}
root.ExportUiI18n={t,language};if(language==='ja'){attach();const watcher=new MutationObserver(attach);watcher.observe(document.body,{childList:true});}
})(window);
