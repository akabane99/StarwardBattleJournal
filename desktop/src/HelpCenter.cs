using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace XzyBattleStats {sealed partial class NativeForm {
 void ConsolidateHelp(FlowLayoutPanel settings){
  var notes=new List<KeyValuePair<string,FoldPanel>>();
  var helpTitles=new HashSet<string>(new[]{"透明度说明","自定义背景说明","使用方法与统计口径","角色积分统计说明","数据范围与说明","分数区间统计说明","排行榜与交手统计说明","逐场记录说明"}.Select(L10n.T));
  foreach(var fold in Tree(this).OfType<FoldPanel>().Where(f=>helpTitles.Contains(f.Title)).ToList()){
   Control parent=fold.Parent;string category=L10n.T("设置");for(var c=parent;c!=null;c=c.Parent){if(c is TabPage){category=c.Text;break;}if(c==rightOverview){category=L10n.T("赛季概览");break;}}
   if(category==L10n.T("队伍组合胜率"))category=L10n.T("队伍组合");parent.Controls.Remove(fold);notes.Add(new KeyValuePair<string,FoldPanel>(category,fold));
  }
  Action<string,string,string> add=(category,title,text)=>notes.Add(new KeyValuePair<string,FoldPanel>(L10n.T(category),(FoldPanel)Fold(L10n.T(title),new OutlineLabel{Text=L10n.T(text),Padding=new Padding(8)},100)));
  add("赛季概览","刷新战绩说明","快速刷新战绩：与本地各模式最新对局重合后停止；全量刷新战绩：扫描官网列表后去重，补查历史缺口和旧详情。");
  add("逐场记录","详情说明","2v2 详情中胜方蓝色、负方红色，整行渐变透出背景；队伍行透明度为当前主题透明度减 10 个百分点，最低 0%。例如主题为 30%，队伍行为 20%，文字和头像保持清晰。1v1 详情固定我方在左、对手在右，同时显示双方数据，无需左右滑动。K/D 为击败 / 被击败；被锁定数据按官网比例显示，缺失项目显示未记录。");
  add("逐场记录","1v1 天梯","1v1 官网项目不同：输出、存活角色、击败觉醒敌人。");
  add("对手角色","统计口径与使用方法","1v1：双方出战阵容角色共同出现时的整场胜率；每个角色每场计一次。队伍和队友统计适用于 2v2。");
  add("对手角色","2v2 天梯","2v2：个人对位仅用本人角色；队伍组合包括队友，A+B 与 B+A 合并，A+A 保留。各组合每场计一次。");
  add("设置","裁剪背景","拖动图片选择显示区域，用缩放调整取景；可重置，确认后才保存。取消保留原背景。重新调整时使用保留的完整图片副本。取景框按当前画面比例显示。");
  add("设置","统计排序","可点击表头排序。CSV 使用当前账号赛季范围；选择全部模式时导出合计，其他筛选不影响导出。");
  add("排行榜","角色周榜说明","角色胜率榜来自国服官网每周公开数据，可独立选择统计期、模式和分数段；与个人战绩筛选无关。选择未缓存的历史统计期后自动获取，点击胜率、登场率或 Ban率表头排序。2v2 合并胜率按分段对局占比 × 角色登场率加权估算；1v1 使用等分段均值，并非实际合并胜率。Ban率显示各分段范围，多分段按最高值排序。官网不公开实际场数；联网失败保留已完成分段。");
  AddHelpHeading(settings,L10n.T("使用说明"));
  foreach(string category in new[]{"赛季概览","逐场记录","队伍组合","队友战绩","对手战绩","对手角色","排行榜","设置"}.Select(L10n.T)){
   var group=notes.Where(n=>n.Key==category).ToList();if(group.Count==0)continue;AddHelpHeading(settings,category);foreach(var item in group){item.Value.MakeHelp();item.Value.Width=600;settings.Controls.Add(item.Value);}
  }
 }
 static void AddHelpHeading(FlowLayoutPanel settings,string text){var label=new OutlineLabel{Text=text,Tag="help-center",Width=600,Height=48,Padding=new Padding(4,12,4,4),Font=new Font(settings.Font,FontStyle.Bold)};label.FontChanged+=delegate{label.Height=Math.Max(38,label.Font.Height*2+label.Padding.Vertical);};settings.Controls.Add(label);}
}}
