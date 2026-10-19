package cn.local.starward;
public final class CropChecks {
    static void check(boolean ok,String why){if(!ok)throw new AssertionError(why);}
    static void close(double a,double b){check(Math.abs(a-b)<.001,a+" != "+b);}
    static void valid(BackgroundCropGeometry c){double[] b=c.bounds();check(b[0]>=-.001&&b[1]>=-.001&&b[0]+b[2]<=c.width+.001&&b[1]+b[3]<=c.height+.001,"crop inside source");close(b[2]/b[3],c.aspect);}
    public static void main(String[] args){BackgroundCropGeometry c=new BackgroundCropGeometry(900,600,.5);double[] b=c.bounds();close(b[0],300);close(b[2],300);close(b[3],600);c.pan(100000,0,300);close(c.bounds()[0],0);c.pan(-100000,0,300);close(c.bounds()[0],600);c.reset();c.zoomTo(2);b=c.bounds();close(b[0]+b[2]/2,450);close(b[1]+b[3]/2,300);c.pan(100000,100000,300);close(c.bounds()[0],0);close(c.bounds()[1],0);c.restore(.8,.2,3);close(c.x,.8);close(c.zoom,3);c.reset();close(c.zoom,1);
     for(double aspect:new double[]{.2,.45,1,1.8,5})for(int i=0;i<100;i++){BackgroundCropGeometry g=new BackgroundCropGeometry(2000,1000,aspect);g.zoomTo(i/10d);g.pan(i*300-15000,10000-i*200,393);valid(g);}c.restore(Double.NaN,Double.POSITIVE_INFINITY,-20);valid(c);check(c.zoom==1,"invalid zoom clamped");System.out.println("PASS Android crop geometry: aspect, precise off-center region, drag limits, zoom focus, reset, restore and invalid values.");}
}
