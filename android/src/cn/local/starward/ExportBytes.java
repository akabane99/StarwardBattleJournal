package cn.local.starward;
import java.io.*;
/** Pure file-writing step, independent of Activity lifetime and UI thread. */
final class ExportBytes {
 interface Progress {void percent(int value);}
 static void write(OutputStream out,byte[] bytes,Progress progress)throws IOException {long last=0;for(int offset=0;offset<bytes.length;offset+=65536){if(Thread.currentThread().isInterrupted())throw new InterruptedIOException();int size=Math.min(65536,bytes.length-offset);out.write(bytes,offset,size);long now=System.currentTimeMillis();if(now-last>=100||offset+size==bytes.length){last=now;progress.percent((int)((long)(offset+size)*100/bytes.length));}}out.flush();}
}
