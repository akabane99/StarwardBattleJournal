using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace XzyBattleStats {
 sealed class WeeklyTrendCanvas:Control {
  public List<KeyValuePair<string,double>> Points=new List<KeyValuePair<string,double>>();
  public WeeklyTrendCanvas(){DoubleBuffered=true;Dock=DockStyle.Top;Height=180;}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;float left=45,top=12,width=Math.Max(10,Width-65),height=Math.Max(10,Height-50);using(var line=new Pen(Color.FromArgb(55,ForeColor)))using(var ink=new SolidBrush(ForeColor))using(var accent=new Pen(Color.FromArgb(62,145,208),3))using(var dot=new SolidBrush(accent.Color)){
   foreach(int n in new[]{0,50,100}){float y=top+height-height*n/100;g.DrawLine(line,left,y,left+width,y);g.DrawString(n+"%",Font,ink,0,y-Font.Height/2);}
   var ps=Points.Select((p,i)=>new PointF(left+width*(Points.Count==1?.5f:i/(float)(Points.Count-1)),top+height-(float)p.Value*height/100)).ToArray();if(ps.Length>1)g.DrawLines(accent,ps);foreach(var p in ps)g.FillEllipse(dot,p.X-3,p.Y-3,6,6);
   if(Points.Count>0){string first=Points[0].Key.Split(' ')[0],last=Points[Points.Count-1].Key.Split(' ')[0];g.DrawString(first,Font,ink,left,top+height+5);if(Points.Count>1)g.DrawString(last,Font,ink,left+width-g.MeasureString(last,Font).Width,top+height+5);}else g.DrawString(L10n.T("暂无可比较数据"),Font,ink,left,top+height/2);
  }}
 }
}
