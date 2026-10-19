using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.IO;using System.Linq;using System.Threading.Tasks;using System.Windows.Forms;
namespace XzyBattleStats {
 static class CustomBackgroundStore {
  public static string UserFile{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StarwardBattleJournal","custom-background.jpg");}}
  public static void Save(string source,string destination){
   var info=new FileInfo(source);if(info.Length>32L*1024*1024)throw new IOException(L10n.T("图片不能超过 32 MB"));
   string temp=null;
   try{using(var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read))using(var image=Image.FromStream(input,true,true)){
    if(image.Width<=0||image.Height<=0||(long)image.Width*image.Height>100000000L)throw new IOException(L10n.T("图片尺寸过大，请先缩小后再试"));
    try{if(image.PropertyIdList.Contains(0x112)){int o=image.GetPropertyItem(0x112).Value[0];RotateFlipType rotation=o==2?RotateFlipType.RotateNoneFlipX:o==3?RotateFlipType.Rotate180FlipNone:o==4?RotateFlipType.Rotate180FlipX:o==5?RotateFlipType.Rotate90FlipX:o==6?RotateFlipType.Rotate90FlipNone:o==7?RotateFlipType.Rotate270FlipX:o==8?RotateFlipType.Rotate270FlipNone:RotateFlipType.RotateNoneFlipNone;image.RotateFlip(rotation);}}catch(ArgumentException){}
    double ratio=Math.Min(1,2048.0/Math.Max(image.Width,image.Height));using(var result=new Bitmap(Math.Max(1,(int)Math.Round(image.Width*ratio)),Math.Max(1,(int)Math.Round(image.Height*ratio)),PixelFormat.Format24bppRgb)){
     using(var g=Graphics.FromImage(result)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(image,new Rectangle(0,0,result.Width,result.Height));}
     Directory.CreateDirectory(Path.GetDirectoryName(destination));temp=destination+".tmp-"+Guid.NewGuid().ToString("N");var encoder=ImageCodecInfo.GetImageEncoders().Single(c=>c.FormatID==ImageFormat.Jpeg.Guid);using(var parameters=new EncoderParameters(1)){parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,85L);result.Save(temp,encoder,parameters);}
     using(var check=new Bitmap(temp)){if(check.Width!=result.Width||check.Height!=result.Height)throw new IOException(L10n.T("图片保存失败"));}
    }
   }if(File.Exists(destination))File.Replace(temp,destination,null);else File.Move(temp,destination);
   }catch(OutOfMemoryException e){throw new IOException(L10n.T("无法识别图片或图片尺寸过大"),e);}finally{if(temp!=null&&File.Exists(temp))File.Delete(temp);}
  }
 }
 sealed partial class NativeForm {
  string customBackgroundPath=CustomBackgroundStore.UserFile;bool customBackgroundBusy;
  readonly Button customBackgroundButton=new OutlineButton{Text=L10n.T("选择本机背景图片"),AutoSize=true,Padding=new Padding(10,4,10,4)};
  readonly Button cropBackgroundButton=new OutlineButton{Text=L10n.T("调整显示区域"),AutoSize=true,Padding=new Padding(10,4,10,4)};
  void ChooseCustomBackground(){if(customBackgroundBusy)return;using(var picker=new OpenFileDialog{Title=L10n.T("选择本机背景图片"),Filter=L10n.T("图片文件")+"|*.jpg;*.jpeg;*.png;*.bmp;*.gif",CheckFileExists=true,Multiselect=false}){if(picker.ShowDialog(this)==DialogResult.OK)CropCustomBackground(picker.FileName,false);}}
  void EditCustomBackground(){string original=BackgroundCropStore.SourceFile(customBackgroundPath);CropCustomBackground(File.Exists(original)?original:customBackgroundPath,true);}
  async void CropCustomBackground(string source,bool editing){if(customBackgroundBusy)return;customBackgroundBusy=true;customBackgroundButton.Enabled=cropBackgroundButton.Enabled=backgroundChoice.Enabled=false;Bitmap image=null;status.Text=L10n.T("正在处理背景图片…");ShowOperationStatus(status);try{image=await Task.Run(()=>BackgroundCropStore.Read(source));if(IsDisposed)return;string saved=editing&&File.Exists(BackgroundCropStore.SourceFile(customBackgroundPath))&&File.Exists(BackgroundCropStore.StateFile(customBackgroundPath))?File.ReadAllText(BackgroundCropStore.StateFile(customBackgroundPath)):null;using(var dialog=new BackgroundCropDialog(image,ClientSize.Width/(double)ClientSize.Height,saved)){if(dialog.ShowDialog(this)!=DialogResult.OK){status.Text=L10n.T("已取消裁剪，原背景保留。");return;}var selection=dialog.Crop;await Task.Run(()=>BackgroundCropStore.Save(image,selection,customBackgroundPath,editing));}if(IsDisposed)return;ActivateCustomBackground();status.Text=L10n.T("自定义背景已保存并启用。");}catch(Exception e){if(!IsDisposed)status.Text=L10n.T("背景导入失败，原背景保留：")+L10n.T(e.Message);}finally{if(image!=null)image.Dispose();customBackgroundBusy=false;if(!IsDisposed){customBackgroundButton.Enabled=backgroundChoice.Enabled=true;cropBackgroundButton.Enabled=File.Exists(customBackgroundPath);}}}
  void ActivateCustomBackground(){loadedBackgroundKey="";backgroundId="custom";bool ready=settingsReady;settingsReady=false;backgroundChoice.SelectedIndex=Array.IndexOf(BackgroundCatalog.Ids,"custom");settingsReady=ready;LoadBackground();SaveSettings();ApplyBackgroundSurfaces();}
 }
}
