package cn.local.starward;
/** Crop coordinates are in the oriented source image, independent of preview size. */
final class BackgroundCropGeometry {
    final double width,height,aspect;double x=.5,y=.5,zoom=1;
    BackgroundCropGeometry(double width,double height,double aspect){this.width=width;this.height=height;this.aspect=Double.isFinite(aspect)?Math.max(.2,Math.min(5,aspect)):.5;}
    private static double clamp(double n,double lo,double hi){return Double.isFinite(n)?Math.max(lo,Math.min(hi,n)):lo;}
    double[] bounds(){double w=Math.min(width,height*aspect)/clamp(zoom,1,4),h=Math.min(height,w/aspect);return new double[]{Math.max(0,(width-w)*clamp(x,0,1)),Math.max(0,(height-h)*clamp(y,0,1)),w,h};}
    void pan(double dx,double dy,double frameWidth){double[] b=bounds();double scale=frameWidth/b[2];if(width>b[2]+.0001)x=clamp(x-dx/(scale*(width-b[2])),0,1);if(height>b[3]+.0001)y=clamp(y-dy/(scale*(height-b[3])),0,1);}
    void zoomTo(double value){double[] old=bounds();zoom=clamp(value,1,4);double[] b=bounds();x=width>b[2]?(old[0]+old[2]/2-b[2]/2)/(width-b[2]):.5;y=height>b[3]?(old[1]+old[3]/2-b[3]/2)/(height-b[3]):.5;x=clamp(x,0,1);y=clamp(y,0,1);}
    void restore(double px,double py,double z){x=clamp(px,0,1);y=clamp(py,0,1);zoom=clamp(z,1,4);}
    void reset(){x=y=.5;zoom=1;}
}
