// Loaded after core.js in a Blob worker; no network or account access.
self.onmessage=function(event){try{
 const job=event.data,db=Battle.archiveValidate(Battle.lossless(job.Database));
 const result=Battle.importFiles(db,job.Files,{continueOnError:!!job.ContinueOnError,progress:(done,total,stage)=>self.postMessage({Progress:{Done:done,Total:total,Stage:stage}})});
 self.postMessage({Result:{Database:JSON.stringify(result.Data),Results:result.Results.map(r=>({Key:Battle.key(r.Data),SeasonName:r.Data.SeasonName,MergeNote:r.Data.MergeNote,Added:r.Added,Duplicates:r.Duplicates,Improved:r.Improved,Retained:r.Retained})),Accepted:result.Accepted,Errors:result.Errors}});
}catch(e){self.postMessage({Error:e.message||String(e)});}};
