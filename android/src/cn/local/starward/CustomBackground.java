package cn.local.starward;
import android.content.Context;
import android.graphics.*;
import android.media.ExifInterface;
import android.net.Uri;
import android.util.AtomicFile;
import android.webkit.WebResourceResponse;
import java.io.*;
import java.util.*;

/** A private, bounded copy of the chosen image. Never retain access to arbitrary URIs. */
final class CustomBackground {
    // Asset URLs can bypass WebView interception. This reserved host is served only in-app.
    static final String URL="https://app.starward.invalid/custom-background.jpg";
    static final int MAX_BYTES=32*1024*1024,MAX_SIDE=2048;
    private static final Object LOCK=new Object();
    private static AtomicFile file(Context context){return new AtomicFile(new File(context.getFilesDir(),"custom-background.jpg"));}
    private static AtomicFile original(Context context){return new AtomicFile(new File(context.getFilesDir(),"custom-background-source.jpg"));}
    static boolean hasOriginal(Context context){synchronized(LOCK){try(InputStream ignored=original(context).openRead()){return true;}catch(IOException e){return false;}}}
    static Uri editUri(Context context){synchronized(LOCK){AtomicFile source=original(context);try(InputStream ignored=source.openRead()){return Uri.fromFile(source.getBaseFile());}catch(IOException e){return Uri.fromFile(file(context).getBaseFile());}}}
    static String url(Context context){synchronized(LOCK){AtomicFile f=file(context);try(InputStream ignored=f.openRead()){return URL+"?v="+f.getBaseFile().lastModified()+"-"+f.getBaseFile().length();}catch(IOException e){return "";}}}
    static WebResourceResponse response(Context context){synchronized(LOCK){try{return new WebResourceResponse("image/jpeg",null,200,"OK",Collections.singletonMap("Cache-Control","no-store"),file(context).openRead());}catch(IOException e){return new WebResourceResponse("image/jpeg",null,404,"Not Found",Collections.singletonMap("Cache-Control","no-store"),new ByteArrayInputStream(new byte[0]));}}}
    static Bitmap read(Context context,Uri uri)throws IOException {
        File source=File.createTempFile("background-",".input",context.getCacheDir());Bitmap decoded=null,scaled=null,oriented=null,opaque=null;boolean delivered=false;
        try{
            try(InputStream in=context.getContentResolver().openInputStream(uri);OutputStream out=new FileOutputStream(source)){if(in==null)throw new IOException("无法读取图片");byte[] buffer=new byte[8192];int n,total=0;while((n=in.read(buffer))!=-1){total+=n;if(total>MAX_BYTES)throw new IOException("图片不能超过 32 MB");out.write(buffer,0,n);}}
            BitmapFactory.Options bounds=new BitmapFactory.Options();bounds.inJustDecodeBounds=true;BitmapFactory.decodeFile(source.getPath(),bounds);
            if(bounds.outWidth<=0||bounds.outHeight<=0)throw new IOException("无法识别图片，请选择 JPG、PNG 或 WebP");
            int sample=1;while(((long)Math.max(bounds.outWidth,bounds.outHeight)+sample-1)/sample>MAX_SIDE)sample*=2;
            BitmapFactory.Options options=new BitmapFactory.Options();options.inSampleSize=sample;options.inPreferredConfig=Bitmap.Config.ARGB_8888;decoded=BitmapFactory.decodeFile(source.getPath(),options);
            if(decoded==null)throw new IOException("无法读取图片");
            float ratio=Math.min(1f,MAX_SIDE/(float)Math.max(decoded.getWidth(),decoded.getHeight()));scaled=Bitmap.createScaledBitmap(decoded,Math.max(1,Math.round(decoded.getWidth()*ratio)),Math.max(1,Math.round(decoded.getHeight()*ratio)),true);
            int orientation=1;try{orientation=new ExifInterface(source.getPath()).getAttributeInt(ExifInterface.TAG_ORIENTATION,1);}catch(IOException ignored){}
            Matrix transform=new Matrix();switch(orientation){case 2:transform.setScale(-1,1);break;case 3:transform.setRotate(180);break;case 4:transform.setScale(1,-1);break;case 5:transform.setRotate(90);transform.postScale(-1,1);break;case 6:transform.setRotate(90);break;case 7:transform.setRotate(270);transform.postScale(-1,1);break;case 8:transform.setRotate(270);break;}
            oriented=Bitmap.createBitmap(scaled,0,0,scaled.getWidth(),scaled.getHeight(),transform,true);
            opaque=Bitmap.createBitmap(oriented.getWidth(),oriented.getHeight(),Bitmap.Config.ARGB_8888);Canvas canvas=new Canvas(opaque);canvas.drawColor(Color.WHITE);canvas.drawBitmap(oriented,0,0,new Paint(Paint.FILTER_BITMAP_FLAG));
            delivered=true;return opaque;
        }catch(OutOfMemoryError e){throw new IOException("图片尺寸过大，请先缩小后再试",e);}finally{Set<Bitmap> images=new HashSet<>(Arrays.asList(decoded,scaled,oriented,opaque));if(delivered)images.remove(opaque);for(Bitmap b:images)if(b!=null&&!b.isRecycled())b.recycle();source.delete();}
    }
    static void save(Context context,Uri uri)throws IOException {Bitmap image=read(context,uri);try{saveCrop(context,image,new BackgroundCropGeometry(image.getWidth(),image.getHeight(),image.getWidth()/(double)image.getHeight()),false);}finally{image.recycle();}}
    static void saveCrop(Context context,Bitmap source,BackgroundCropGeometry crop,boolean preserveSource)throws IOException {
        double[] b=crop.bounds();double scale=Math.min(MAX_SIDE/Math.max(b[2],b[3]),Math.max(1,64/Math.max(b[2],b[3])));int w=Math.max(1,(int)Math.round(b[2]*scale)),h=Math.max(1,(int)Math.round(b[3]*scale));Bitmap result=null;
        try{result=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);Canvas canvas=new Canvas(result);canvas.drawColor(Color.WHITE);canvas.scale((float)(w/b[2]),(float)(h/b[3]));canvas.translate(-(float)b[0],-(float)b[1]);canvas.drawBitmap(source,0,0,new Paint(Paint.FILTER_BITMAP_FLAG));
            synchronized(LOCK){AtomicFile cropped=file(context),full=original(context);FileOutputStream out=null,fullOut=null;try{out=cropped.startWrite();if(!preserveSource||!full.getBaseFile().exists()){fullOut=full.startWrite();if(!source.compress(Bitmap.CompressFormat.JPEG,85,fullOut))throw new IOException("图片保存失败");}if(!result.compress(Bitmap.CompressFormat.JPEG,85,out))throw new IOException("图片保存失败");cropped.finishWrite(out);out=null;if(fullOut!=null){full.finishWrite(fullOut);fullOut=null;}}catch(Exception e){if(out!=null)cropped.failWrite(out);if(fullOut!=null)full.failWrite(fullOut);throw new IOException("图片保存失败",e);}}
        }catch(OutOfMemoryError e){throw new IOException("图片尺寸过大，请先缩小后再试",e);}finally{if(result!=null)result.recycle();}
    }
}
