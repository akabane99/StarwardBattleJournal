using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Drawing;using System.Windows.Forms;
namespace XzyBattleStats {static class PairFilterChecks {
 static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Get(NativeForm f,string name){return typeof(NativeForm).GetField(name,Flags).GetValue(f);}
 static void Set(NativeForm f,string name,object value){typeof(NativeForm).GetField(name,Flags).SetValue(f,value);}
 static void Call(NativeForm f,string name){typeof(NativeForm).GetMethod(name,Flags).Invoke(f,null);Application.DoEvents();}
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 static string Canonical(object value){var obj=value as Dictionary<string,object>;if(obj!=null)return "{"+string.Join(",",obj.Keys.OrderBy(k=>k,StringComparer.Ordinal).Select(k=>J.Json.Serialize(k)+":"+Canonical(obj[k])))+"}";var array=value as object[];if(array!=null)return "["+string.Join(",",array.Select(Canonical))+"]";return J.Json.Serialize(value);}
 static string Pick(ComboBox box){return box.SelectedItem is Choice?((Choice)box.SelectedItem).Id:"";}
 static void Select(ComboBox box,string id){box.SelectedItem=box.Items.Cast<Choice>().Single(x=>x.Id==id);Application.DoEvents();}
 static void Verify(NativeForm f,Snapshot data,int mode){ComboBox mine=(ComboBox)Get(f,"mine"),enemy=(ComboBox)Get(f,"pairEnemy");var minimum=(NumericUpDown)Get(f,"minimum");var grid=(DataGridView)Get(f,"pairs");var expected=Stats.Pairs(data,mode).Where(p=>(Pick(mine)==""||p.Mine.Id==Pick(mine))&&(Pick(enemy)==""||p.Enemy.Id==Pick(enemy))&&p.Games>=minimum.Value).ToList();Check(grid.Rows.Count==expected.Count,"filtered grid count");foreach(DataGridViewRow row in grid.Rows){string own=Convert.ToString(row.Cells[0].Value),other=Convert.ToString(row.Cells[1].Value);var p=expected.Single(x=>x.Mine.DisplayName==own&&x.Enemy.DisplayName==other);Check(Convert.ToInt32(row.Cells[2].Value)==p.Games&&Convert.ToInt32(row.Cells[3].Value)==p.Wins&&Math.Abs(Convert.ToDouble(row.Cells[5].Value)-100.0*p.Wins/p.Games)<.001,"counts/rates retained");}}
 static void VerifySort(NativeForm f,Snapshot demo){
  var sample=J.Json.Deserialize<Snapshot>(J.Json.Serialize(demo));
  int i=0;
  foreach(var b in sample.Battles.Where(b=>b.Mode==22)){
   string suffix=i++<5?"A":"B";
   b.AllyName="同名";b.AllyUid="friend-"+suffix;
   b.EnemyTeamPlayers[0].Name="同名";b.EnemyTeamPlayers[0].Uid="enemy-"+suffix;
  }
  Set(f,"data",sample);Set(f,"mode",22);Call(f,"Render");
  var tabs=(TabControl)Get(f,"modernTabs");
  var sort=(ComboBox)Get(f,"sortChoice");var direction=(ComboBox)Get(f,"sortDirection");
  var scores=(ComboBox)Get(f,"scoreMode");scores.SelectedIndex=1;
  var enemy=(ComboBox)Get(f,"pairEnemy");
  string id=enemy.Items.Cast<Choice>().First(c=>c.Id!="").Id;Select(enemy,id);
  foreach(int tab in new[]{3,4}){
   tabs.SelectedIndex=tab;Application.DoEvents();
   var grid=(DataGridView)Get(f,tab==3?"teammates":"opponents");
   var name=L10n.T(tab==3?"队友昵称":"对手昵称");
   var rows=grid.Rows.Cast<DataGridViewRow>().Where(r=>Convert.ToString(r.Cells[name].Value)=="同名").ToList();
   Check(rows.Count==2,"distinct accounts with identical names");
   grid.CurrentCell=rows.Last().Cells[name];
   var selected=((System.Data.DataRowView)grid.CurrentRow.DataBoundItem).Row;
   var detail=(DataGridView)Get(f,tab==3?"mateRoles":"opponentRoles");
   var previous=detail.DataSource;
   Check(detail.Rows.Count>0,"selected player shows detail");
   foreach(int key in new[]{0,1})foreach(int order in new[]{0,1}){
    sort.SelectedIndex=key;direction.SelectedIndex=order;Application.DoEvents();
    Check(((System.Data.DataRowView)grid.CurrentRow.DataBoundItem).Row==selected&&previous==detail.DataSource,"sort preserves player and breakdown");
    var column=L10n.T(key==1?"胜率":tab==3?"共同场数":"交手场数");
    var values=grid.Rows.Cast<DataGridViewRow>().Select(r=>Convert.ToDouble(r.Cells[column].Value)).ToArray();
    Check(values.SequenceEqual(order==0?values.OrderByDescending(x=>x):values.OrderBy(x=>x)),"numeric order");
    Check(scores.SelectedIndex==1&&Pick(enemy)==id,"sorting retains chart and pair filter");
    Verify(f,sample,22);
   }
  }
 }
 [STAThread]static void Main(string[] args){try{Application.EnableVisualStyles();foreach(string lang in new[]{"zh","ja"}){L10n.Language=lang;var data=Stats.Decode(args[0]);string original=J.Json.Serialize(data);using(var f=new NativeForm(false,null,null)){Set(f,"data",data);Call(f,"Render");f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-32000,-32000);f.Show();Application.DoEvents();var tabs=(TabControl)Get(f,"modernTabs");tabs.SelectedIndex=5;Application.DoEvents();ComboBox enemy=(ComboBox)Get(f,"pairEnemy"),mine=(ComboBox)Get(f,"mine");Control filterBar=enemy;while(filterBar.Parent!=tabs.TabPages[5]&&filterBar.Parent!=null)filterBar=filterBar.Parent;Check(enemy.Visible&&filterBar is ResponsiveFilterBar,"correct menu");
 foreach(int mode in new[]{22,12,11,21,0}){Set(f,"mode",mode);Call(f,"Render");var ids=data.Battles.Where(b=>(mode==0||b.Mode==mode)&&b.DetailStatus=="ok").SelectMany(b=>b.EnemyRoles).Select(r=>r.Id).Distinct().OrderBy(x=>x).ToList();Check(enemy.Items.Cast<Choice>().Where(x=>x.Id!="").Select(x=>x.Id).OrderBy(x=>x).SequenceEqual(ids),"current scope choices");Select(enemy,"");Select(mine,"");Verify(f,data,mode);foreach(string id in ids){Select(enemy,id);Verify(f,data,mode);}Select(mine,mine.Items.Cast<Choice>().First(x=>x.Id!="").Id);Verify(f,data,mode);((NumericUpDown)Get(f,"minimum")).Value=10000;Verify(f,data,mode);Check(((DataGridView)Get(f,"pairs")).Rows.Count==0,"empty result");((NumericUpDown)Get(f,"minimum")).Value=1;Select(mine,"");Select(enemy,"");}
 string chosen=enemy.Items.Cast<Choice>().First(x=>x.Id!="").Id;Select(enemy,chosen);Call(f,"Render");Check(Pick(enemy)==chosen,"selection retained on rerender");
 var second=J.Json.Deserialize<Snapshot>(J.Json.Serialize(data));second.Uid="DEMO-ACCOUNT-SECOND";second.Battles=second.Battles.Where(b=>b.EnemyRoles.All(r=>r.Id!=chosen)).ToList();Set(f,"data",second);Call(f,"Render");Check(Pick(enemy)=="","invalid choice clears on account change");Verify(f,second,0);
 var combined=Aggregation.Create(new[]{data,second});Set(f,"data",combined);Call(f,"Render");Select(enemy,chosen);Verify(f,combined,0);
 f.ClientSize=new Size(1080,680);Set(f,"uiScale",1.5);Call(f,"ApplyAppearance");f.PerformLayout();Application.DoEvents();using(var image=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(image,new Rectangle(0,0,f.Width,f.Height));image.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pair-filter-layout-"+lang+".png"));}Check(enemy.Bottom<=enemy.Parent.ClientSize.Height,"filter not clipped at minimum width / 150% font");Check(((DataGridView)Get(f,"pairs")).Top>=filterBar.Bottom,"grid starts below wrapping filters");VerifySort(f,data);f.Close();}
 Check(Canonical(J.Json.DeserializeObject(J.Json.Serialize(data)))==Canonical(J.Json.DeserializeObject(original)),"source data unchanged");Console.WriteLine("PASS Windows "+lang+": opponent-role selector, combined filters, all modes, correct statistics, account/aggregate scope and wrapping layout.");}}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}}
