// Keep program-owned UI translations identical across Windows, Android and acquisition overlays.
const fs=require('fs'),path=require('path'),assert=require('assert');
const root=path.resolve(__dirname,'../..'),read=f=>fs.readFileSync(path.join(root,f),'utf8'),write=(f,s)=>fs.writeFileSync(path.join(root,f),s);
const catalog=JSON.parse(read('tools/localization/ja-ui.json'));assert.equal(catalog.Language,'ja');const texts=catalog.Texts;assert(Object.entries(texts).every(([k,v])=>k&&typeof v==='string'&&v));
const json=JSON.stringify(texts);
let s=read('desktop/src/Localization.cs');s=s.replace(/(Texts=J.Json.Deserialize<Dictionary<string,string>>\()"(?:\\.|[^"\\])*"(\);)/,(_,a,b)=>a+JSON.stringify(json)+b);write('desktop/src/Localization.cs',s);
s=read('android/assets/i18n.js');const from=s.indexOf('const texts=')+'const texts='.length,end=s.indexOf(',roles=',from);assert(from>10&&end>from);s=s.slice(0,from)+json+s.slice(end);write('android/assets/i18n.js',s);
s=read('android/src/cn/local/starward/L10n.java');const start=s.indexOf('static{')+'static{'.length,stop=s.indexOf('List<String> keys=',start);assert(start>10&&stop>start);s=s.slice(0,start)+Object.entries(texts).map(([k,v])=>'texts.put('+JSON.stringify(k)+','+JSON.stringify(v)+');').join('\n')+'\n'+s.slice(stop);write('android/src/cn/local/starward/L10n.java',s);
// The injected scripts run standalone. Keep the shared sources out of Android assets.
const template=read('tools/localization/export-ui-i18n.js');
assert(template.includes('const texts={};'));
const overlay=template.replace('const texts={};',()=> 'const texts='+json+';');
const overlap=read('tools/official/latest-overlap.js');
const manual='tools/official/官网导出助手.js';
for(const f of ['android/assets/export-mobile.js','tools/official/自动刷新战绩.js',manual]){
 const value=read(f),start=value.search(/^\(\(\) => \{/m);
 assert(start>0&&value.slice(0,start).includes('root.ExportUiI18n='),'Unknown export script header: '+f);
 write(f,overlay+(f===manual?'':overlap+'\n')+value.slice(start));
}
for(const lang of ['zh','ja']){
 const f='tools/official/官网导出指南'+(lang==='ja'?'-ja':'')+'.html';
 const helper='window.__xzyUiLanguage='+JSON.stringify(lang)+';'+read(manual);
 const url='javascript:'+encodeURIComponent('void(async()=>{'+helper+'})();');
 const html=read(f),link=/(<a id="bookmark"[^>]*href=")[^"]*(")/;
 assert(link.test(html),'Missing bookmark link: '+f);
 write(f,html.replace(link,(_,a,b)=>a+url+b));
}
console.log('Synchronized '+Object.keys(texts).length+' Japanese UI translations and current bookmark guides.');
