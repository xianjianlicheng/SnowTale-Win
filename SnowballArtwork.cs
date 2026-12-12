using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace SnowTale.Windows;

// WINTER_IS_COMING makeSnowballTexture / makeSpeckTexture: stationary lighting, rotating specks.
internal static class SnowballArtwork
{
    private static readonly Bitmap Body=CreateBody();
    private static readonly Bitmap Specks=CreateSpecks();
    private static Bitmap CreateBody()
    {
        var image=new Bitmap(128,128,PixelFormat.Format32bppArgb);
        // Two-center radial gradient. Native y-up highlight (.38,.64) becomes (.38,.36).
        const double cx=48.64,cy=46.08,dx=15.36,dy=17.92,endRadius=70.4;
        var a=dx*dx+dy*dy-endRadius*endRadius;
        for(var y=0;y<128;y++)for(var x=0;x<128;x++)
        {
            var px=x+.5;var py=y+.5;var distance=Math.Sqrt((px-64)*(px-64)+(py-64)*(py-64));
            var coverage=Math.Clamp(63.5-distance,0,1);if(coverage==0)continue;
            var qx=px-cx;var qy=py-cy;var b=-2*(qx*dx+qy*dy);var c=qx*qx+qy*qy;
            var t=Math.Clamp((-b-Math.Sqrt(Math.Max(0,b*b-4*a*c)))/(2*a),0,1);
            var u=t<=.55?t/.55:(t-.55)/.45;
            double[] first=t<=.55?[1,1,1]:[.985,.985,.985];double[] last=t<=.55?[.985,.985,.985]:[.92,.92,.92];
            image.SetPixel(x,y,Color.FromArgb((int)Math.Round(coverage*255),(int)Math.Round((first[0]+(last[0]-first[0])*u)*255),(int)Math.Round((first[1]+(last[1]-first[1])*u)*255),(int)Math.Round((first[2]+(last[2]-first[2])*u)*255)));
        }
        return image;
    }
    private static Bitmap CreateSpecks()
    {
        var image=new Bitmap(128,128,PixelFormat.Format32bppArgb);using var g=Graphics.FromImage(image);g.SmoothingMode=SmoothingMode.AntiAlias;
        using var clip=new GraphicsPath();clip.AddEllipse(6,6,116,116);g.SetClip(clip);
        var random=new Random(2701);
        for(var i=0;i<30;i++)
        {
            var d=3+(float)random.NextDouble()*5;var x=6+(float)random.NextDouble()*108;var y=6+(float)random.NextDouble()*108;
            using var brush=new SolidBrush(Color.FromArgb((int)((.25+random.NextDouble()*.20)*255),210,210,210));g.FillEllipse(brush,x,128-y-d,d,d);
        }
        return image;
    }
    internal static void Draw(Graphics g,float x,float y,float radius,float angle)
    {
        if(radius<=0)return;
        var state=g.Save();g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.DrawImage(Body,new RectangleF(x-radius,y-radius,radius*2,radius*2),new RectangleF(0,0,128,128),GraphicsUnit.Pixel);
        g.TranslateTransform(x,y);g.RotateTransform(angle*180/MathF.PI);
        g.DrawImage(Specks,new RectangleF(-radius,-radius,radius*2,radius*2),new RectangleF(0,0,128,128),GraphicsUnit.Pixel);g.Restore(state);
    }
    internal static void Test(List<string> log,string output)
    {
        var symmetric=true;var opaque=true;var neutral=true;var bright=true;
        for(var y=0;y<128;y++)for(var x=0;x<128;x++)
        {
            var pixel=Body.GetPixel(x,y);if(pixel.A>0){neutral &= pixel.R==pixel.G&&pixel.G==pixel.B;bright &= pixel.R>=234;}
            symmetric &= Body.GetPixel(x,y).A==Body.GetPixel(127-x,y).A && Body.GetPixel(x,y).A==Body.GetPixel(x,127-y).A;
            if(Math.Pow(x+.5-64,2)+Math.Pow(y+.5-64,2)<60*60)opaque &= Body.GetPixel(x,y).A==255;
        }
        SelfTest.Check(symmetric&&opaque,"Snowball body has circular symmetric alpha and no interior holes",log);
        SelfTest.Check(neutral&&bright,"Snowball is neutral white with bright shadows and no blue tint",log);
        using var gallery=new Bitmap(800,220);using var g=Graphics.FromImage(gallery);g.Clear(Color.FromArgb(18,27,43));
        using var font=new Font("Segoe UI",12);
        for(var i=0;i<5;i++){Draw(g,80+i*160,100,48,i*MathF.PI/2);g.DrawString($"{i*90}°",font,Brushes.White,65+i*160,166);}
        gallery.Save(Path.Combine(output,"snowball-roll.png"));
        using var first=new Bitmap(128,128);using var second=new Bitmap(128,128);
        using(var a=Graphics.FromImage(first))Draw(a,64,64,60,0);
        using(var b=Graphics.FromImage(second))Draw(b,64,64,60,MathF.PI/2);
        var changed=0;for(var y=0;y<128;y++)for(var x=0;x<128;x++)if(first.GetPixel(x,y)!=second.GetPixel(x,y))changed++;
        SelfTest.Check(changed>100,"Rotating speck layer produces visible frame changes",log);
    }
}
