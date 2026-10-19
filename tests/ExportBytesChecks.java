package cn.local.starward;
import java.io.*;import java.util.*;import java.nio.charset.StandardCharsets;
public final class ExportBytesChecks {
 static void check(boolean b,String why){if(!b)throw new RuntimeException(why);}
 public static void main(String[] args)throws Exception{String text=String.join("",Collections.nCopies(200000,"中文𠮷,1791612737000000122\n"));byte[] bytes=text.getBytes(StandardCharsets.UTF_8);ByteArrayOutputStream out=new ByteArrayOutputStream();List<Integer> values=new ArrayList<>();ExportBytes.write(out,bytes,v->values.add(v));check(Arrays.equals(bytes,out.toByteArray()),"UTF8/long IDs/chunk boundaries intact");check(!values.isEmpty()&&values.get(values.size()-1)==100,"actual progress completes at 100");for(int i=1;i<values.size();i++)check(values.get(i)>=values.get(i-1),"monotonic progress");
 final List<Integer> failed=new ArrayList<>();try{ExportBytes.write(new OutputStream(){int written;public void write(int v)throws IOException{if(++written>1000)throw new IOException("SIMULATED_IO_ERROR");}},bytes,v->failed.add(v));throw new RuntimeException("failure required");}catch(IOException e){check(!failed.contains(100),"failed write never reports completion");}
 Thread.currentThread().interrupt();try{ExportBytes.write(new ByteArrayOutputStream(),bytes,v->{});throw new RuntimeException("interruption required");}catch(InterruptedIOException expected){}finally{Thread.interrupted();}
 System.out.println("PASS Android file writer: exact Unicode/long-ID output, monotonic byte progress, failure propagation and interruption without false completion.");}
}
