// core.js is loaded before this worker; it has no network or native account access.
self.onmessage=function(event){try{const job=event.data,C=Battle,s=job.Data;let text;
if(job.Kind==='json')text=JSON.stringify(s);
else if(job.Kind==='stats')text=C.csv(s,job.CsvKind,job.All);
else if(job.Kind==='scores'){if(!s.IsAggregate)text=C.scoreCsv(s);else{const quote=v=>'"'+String(v).replace(/^[=+\-@\t\r]/,"'").replace(/"/g,'""')+'"',lines=[];for(const source of s.ViewSources){const rows=C.scoreCsv(source).replace(/^\ufeff/,'').split('\r\n');if(!lines.length)lines.push('账号,区服,'+rows[0]);for(const row of rows.slice(1))lines.push(quote(source.Name)+','+quote(source.GameCode)+','+row);}text='\ufeff'+lines.join('\r\n');}}
else if(job.Kind==='opponents'){const quote=v=>'"'+String(v).replace(/^[=+\-@\t\r]/,"'").replace(/"/g,'""')+'"',lines=['模式,对手昵称,交手场数,你的胜场,你的负场,你的胜率,对手角色'];for(const mode of job.Mode===0?[0]:C.modes)for(const r of C.opponents(s,mode))lines.push([C.label(mode),r.Name,r.Games,r.Wins,r.Losses,r.Rate,r.Roles.map(x=>x.Role.Name+' '+x.Games+'场 / '+x.Rate).join('；')].map(quote).join(','));text='\ufeff'+lines.join('\r\n');}
else throw Error('导出类型无效');self.postMessage({Text:text});}catch(e){self.postMessage({Error:e.message||String(e)});}};
