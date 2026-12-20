using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.CompilerServices;

namespace FxePet.Core;

public static class SpriteColorGrader
{
    static double Ramp(double a, double b, double x) {
        double t = Math.Clamp((x-a)/(b-a),0,1);
        return t*t*(3-2*t);
    }
    static byte Q(double v) => (byte)Math.Clamp((int)Math.Round(v),0,255);
    public static BitmapSource Apply(BitmapSource source) => Transform(source, null);

    // One variant per live frame. Never layer a solid white wash over the ink.
    sealed class Variant { public int Level; public BitmapSource? Result; }
    static readonly ConditionalWeakTable<BitmapSource,Variant> Cache = new();
    public static BitmapSource Adjust(BitmapSource frame,double brightness) {
        int level = Math.Clamp((int)Math.Round(brightness*100),30,140);
        if(level==100) return frame;
        var entry=Cache.GetValue(frame, _=>new Variant());
        if(entry.Level!=level || entry.Result==null) {
            var lut=new byte[256];
            for(int i=0;i<256;i++) {
                double v=i/255.0;
                lut[i]=Q(level<100? i*level/100.0 : i+(level-100)*1.32*v*v*(1-v)*4);
            }
            entry.Result=Transform(frame,lut);
            entry.Level=level;
        }
        return entry.Result;
    }
    static BitmapSource Transform(BitmapSource source,byte[]? lut) {
        BitmapSource src=source.Format==PixelFormats.Bgra32 ? source :
            new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int w=src.PixelWidth,h=src.PixelHeight,stride=4*w;
        var pixels=new byte[stride*h];
        src.CopyPixels(pixels,stride,0);
        for(int i=0;i<pixels.Length;i+=4) {
            if(pixels[i+3]==0) continue;
            if(lut!=null) {
                for(int j=i;j<i+3;j++) pixels[j]=lut[pixels[j]];
                continue;
            }
            double r=pixels[i+2],g=pixels[i+1],b=pixels[i];
            double warm=Ramp(22,65,r-g)*Ramp(85,180,r)*(1-Ramp(228,255,r));
            double skin=1-Ramp(4,15,b-g);
            double cloth=(1-Ramp(9,38,r-g))*Ramp(8,43,g)*(1-Ramp(100,218,g));
            double ends=Ramp(192,240,g)*(1-Ramp(24,52,r-g));
            pixels[i+2]=Q(r+warm*(12+4*skin)-cloth*3+ends*4);
            pixels[i+1]=Q(g+warm*(-6+12*skin)-cloth*3+ends*2);
            pixels[i]=Q(b+warm*(1+4*skin)+cloth*9+ends*3);
        }
        var bitmap=BitmapSource.Create(w,h,source.DpiX,source.DpiY,PixelFormats.Bgra32,null,pixels,stride);
        bitmap.Freeze();
        return bitmap;
    }
}
