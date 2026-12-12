using System.Drawing.Drawing2D;
namespace SnowTale.Windows;
internal static class PrizeArtwork
{
    internal static void Draw(Graphics g,int kind,float alpha)
    {
        Color A(Color c)=>Color.FromArgb((int)(alpha*c.A),c);
        using var red=new SolidBrush(A(Color.FromArgb(230,41,56)));using var gold=new SolidBrush(A(Color.FromArgb(250,204,61)));using var brown=new SolidBrush(A(Color.FromArgb(158,97,51)));using var white=new Pen(A(Color.White),3.4f){StartCap=LineCap.Round,EndCap=LineCap.Round};using var dark=new SolidBrush(A(Color.FromArgb(31,31,31)));
        using(var glow=new SolidBrush(Color.FromArgb((int)(alpha*86),255,224,107)))g.FillEllipse(glow,-12,-12,24,24);
        switch(kind%4)
        {
            case 0:g.FillEllipse(brown,-5.8f,-4.8f,11.6f,11.6f);g.FillEllipse(brown,-6.9f,3.9f,4.6f,4.6f);g.FillEllipse(brown,2.3f,3.9f,4.6f,4.6f);using(var muzzle=new SolidBrush(A(Color.FromArgb(240,209,168))))g.FillEllipse(muzzle,-2.7f,-2.5f,5.4f,4.2f);g.FillEllipse(dark,-3,1.4f,2,2);g.FillEllipse(dark,1,1.4f,2,2);g.FillEllipse(red,-3.5f,-6.8f,7,3.2f);break;
            case 1:g.DrawLine(white,-1,-7,-1,4);g.DrawArc(white,-1,.8f,6.4f,6.4f,0,180);foreach(var y in new[]{-4,0,4})g.FillRectangle(red,-2.8f,y-.9f,3.6f,1.8f);break;
            case 2:var pts=Enumerable.Range(0,10).Select(i=>{var a=i*MathF.PI/5-MathF.PI/2;var r=i%2==0?8.2f:3.6f;return new PointF(MathF.Cos(a)*r,-MathF.Sin(a)*r);}).ToArray();g.FillPolygon(gold,pts);break;
            default:using(var bell=new GraphicsPath()){bell.AddBezier(-6,-4,-5.33f,2,-3.33f,5.33f,0,6);bell.AddBezier(0,6,3.33f,5.33f,5.33f,2,6,-4);bell.CloseFigure();g.FillPath(gold,bell);}g.FillEllipse(red,-2,-7.2f,4,4);g.FillEllipse(red,-3.5f,4.7f,7,3);break;
        }
    }
}
