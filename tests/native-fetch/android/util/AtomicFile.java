package android.util;import java.io.*;
public class AtomicFile {private final File file;public AtomicFile(File f){file=f;}public File getBaseFile(){return file;}public InputStream openRead()throws IOException{return new FileInputStream(file);}}
