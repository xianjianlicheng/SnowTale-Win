using System.Drawing.Drawing2D;
namespace SnowTale.Windows;

internal static class GoldenSleigh
{
    // Source: Screensaver.swift spawnGoldenSantaSleigh; upward-positive local coordinates.
    internal static void Draw(Graphics g,float x,float y,float direction,float time)
    {
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(direction*.70f,-.70f);
        using var stroke=new Pen(Color.FromArgb(217,255,235,163),1.5f){StartCap=LineCap.Round,EndCap=LineCap.Round};
        using var fill=new SolidBrush(Color.FromArgb(173,46,33,20));using var light=new SolidBrush(stroke.Color);
        using(var runner=new GraphicsPath()){runner.AddLine(-50,-5,-6,-5);runner.AddBezier(-6,-5,.67f,-5,4,-2.67f,4,2);g.DrawPath(stroke,runner);}
        using(var body=new GraphicsPath())
        {
            body.AddBezier(-46,-1,-47.33f,6.33f,-45.33f,13.33f,-40,15);body.AddLine(-40,15,-22,10);body.AddBezier(-22,10,-14,7.33f,-8,8.33f,-4,13);body.AddLine(-4,13,-8,-1);body.CloseFigure();g.FillPath(fill,body);g.DrawPath(stroke,body);
        }
        g.FillEllipse(light,-22.5f,12.5f,11,11);
        var previous=new PointF(-12,13);
        for(var i=0;i<4;i++)
        {
            var rx=22+i*26;var ry=4+(i%2)*4+1.5f+1.5f*MathF.Sin(time*MathF.PI/.32f);
            g.DrawLine(stroke,previous,new PointF(rx-2,ry+4));previous=new(rx-2,ry+4);
            g.FillEllipse(fill,rx-8,ry-4,16,8);g.DrawEllipse(stroke,rx-8,ry-4,16,8);
            g.DrawLines(stroke,new PointF[]{new(rx+5,ry+2),new(rx+10,ry+9),new(rx+14,ry+8)});
            g.DrawLine(stroke,rx+9,ry+9,rx+7,ry+15);g.DrawLine(stroke,rx-6,ry-3,rx-11,ry-9);g.DrawLine(stroke,rx+5,ry-3,rx+11,ry-8);
            if(i==3){using var red=new SolidBrush(Color.FromArgb(255,61,61));g.FillEllipse(red,rx+12.5f,ry+5.5f,5,5);}
        }
        g.Restore(state);
    }
}
