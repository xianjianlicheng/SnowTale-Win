using System.Drawing.Drawing2D;
namespace SnowTale.Windows;

internal static class WinterVisuals
{
    internal static float ZoomAt(double seconds)
    {
        var phase=(float)(seconds%56)/28;return 1+.045f*(phase<=1?phase:2-phase);
    }
    internal static string Countdown(DateTime now)
    {
        if(now.Month==12&&now.Day==24)return "平安夜快乐 · Silent Night";
        if(now.Month==12&&now.Day==25)return "圣诞快乐 · Merry Christmas";
        var target=new DateTime(now.Year+(now.Month==12&&now.Day>25?1:0),12,25);
        return $"距离圣诞节还有 {(target-now.Date).Days} 天 · Merry Christmas";
    }
    internal static void Glow(Graphics g,float x,float y,float width,float height,Color color,float alpha)
    {
        if(width<=0||height<=0||alpha<=0)return;
        using var p=new GraphicsPath();p.AddEllipse(x-width/2,y-height/2,width,height);
        using var brush=new PathGradientBrush(p){CenterColor=Color.FromArgb((int)(Math.Clamp(alpha,0,1)*255),color),SurroundColors=[Color.FromArgb(0,color)]};g.FillPath(brush,p);
    }
    internal static void Crystal(Graphics g,float x,float y,float radius,float angle,Color color)
    {
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle*180/MathF.PI);
        using var pen=new Pen(color,Math.Max(.65f,radius*.10f)){StartCap=LineCap.Round,EndCap=LineCap.Round};
        for(var i=0;i<6;i++)
        {
            var a=i*MathF.PI/3;var dx=MathF.Cos(a);var dy=MathF.Sin(a);g.DrawLine(pen,0,0,dx*radius,dy*radius);
            foreach(var side in new[]{-1,1}){var branch=a+side*MathF.PI/3;g.DrawLine(pen,dx*radius*.58f,dy*radius*.58f,dx*radius*.58f+MathF.Cos(branch)*radius*.25f,dy*radius*.58f+MathF.Sin(branch)*radius*.25f);}
        }
        g.Restore(state);
    }
    internal static GraphicsPath Capsule(RectangleF rect)
    {
        var p=new GraphicsPath();var d=Math.Min(rect.Height,rect.Width);p.AddArc(rect.X,rect.Y,d,d,90,180);p.AddArc(rect.Right-d,rect.Y,d,d,270,180);p.CloseFigure();return p;
    }
}
