using System.Drawing.Drawing2D;
namespace SnowTale.Windows;

internal static class PlowArtwork
{
    // Source: SnowScene+Festive.swift makeSnowplow, coordinates retained.
    internal static void Draw(Graphics g,int style,float time,float speed)
    {
        Color C(double r,double green,double b)=>Color.FromArgb((int)Math.Round(r*255),(int)Math.Round(green*255),(int)Math.Round(b*255));
        var colors=style switch {
            1=>new[]{C(.86,.16,.20),C(.96,.78,.24),C(.14,.54,.30),C(1,.86,.28),C(.72,.90,1),C(.94,.80,.36),C(.72,.52,.14)},
            2=>new[]{C(.74,.44,.22),C(.99,.97,.94),C(.90,.22,.28),C(1,.46,.62),C(.76,.92,.98),C(.98,.95,.92),C(.88,.22,.28)},
            3=>new[]{C(.32,.72,.96),C(.86,.96,1),C(.20,.48,.80),C(.68,.94,1),C(.90,.98,1),C(.82,.94,1),C(.42,.72,.92)},
            _=>new[]{C(.98,.76,.14),C(.85,.60,.08),C(.16,.18,.22),C(1,.45,.08),C(.66,.84,.98),C(.76,.80,.86),C(.52,.56,.62)}};
        var main=colors[0];var trim=colors[1];var accent=colors[2];var charcoal=C(.16,.18,.22);var tire=C(.12,.13,.15);
        void E(Color c,float x,float y,float r){using var b=new SolidBrush(c);g.FillEllipse(b,x-r,y-r,r*2,r*2);}
        void R(Color c,float x,float y,float w,float h,float radius=0,float angle=0)
        {
            var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle*180/MathF.PI);using var b=new SolidBrush(c);
            if(radius==0)g.FillRectangle(b,-w/2,-h/2,w,h);
            else {using var p=new GraphicsPath();var d=Math.Min(radius*2,Math.Min(w,h));p.AddArc(-w/2,-h/2,d,d,180,90);p.AddArc(w/2-d,-h/2,d,d,270,90);p.AddArc(w/2-d,h/2-d,d,d,0,90);p.AddArc(-w/2,h/2-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);}
            g.Restore(state);
        }
        void Q(GraphicsPath p,PointF a,PointF c,PointF b)=>p.AddBezier(a,new(a.X+(c.X-a.X)*2/3,a.Y+(c.Y-a.Y)*2/3),new(b.X+(c.X-b.X)*2/3,b.Y+(c.Y-b.Y)*2/3),b);
        if(style==1){R(C(.14,.60,.34),-24,27,11,10,1.5f);R(trim,-24,27,2.5f,10);R(trim,-11,28,12,12,1.5f);R(main,-11,28,2.5f,12);}
        else {using var p=new GraphicsPath();Q(p,new(-32,24),new(-18,31),new(-4,24));p.CloseFigure();using var snow=new SolidBrush(C(.98,.98,.98));g.FillPath(snow,p);}
        R(main,-18,16,32,16,3.5f);
        if(style is 0 or 2){foreach(var x in new[]{-27,-19,-11})R(accent,x,13,3.5f,9,1,-.38f);}
        if(style==2){R(trim,-18,23,32,3,1.5f);foreach(var x in new[]{-26,-18,-10})E(x==-18?Color.Green:accent,x,20,1.8f);}
        if(style==1){R(trim,-18,16,32,3,1.2f);using var wreath=new Pen(accent,2.4f);g.DrawEllipse(wreath,-22.5f,11.5f,9,9);E(main,-18,20,1.3f);}
        if(style==3){R(trim,-18,16,32,3.5f,1.5f);foreach(var x in new[]{-25,-18,-11})E(Color.White,x,16,1.6f);}
        R(main,11,19,24,22,4.5f);R(trim,11,29.2f,23,3.5f,1.7f);R(colors[4],15,22,12,10,2);
        E(Color.FromArgb((int)(40+200*(.5+.5*Math.Sin(time*Math.PI/.26))),colors[3]),12,33.5f,6.5f);R(colors[3],12,32.5f,5.5f,4.2f,1.5f);
        if(style==3){using var runner=new GraphicsPath();runner.AddLine(-35,2,24,2);Q(runner,new(24,2),new(30,2),new(31,8));using var pen=new Pen(trim,3.2f);g.DrawPath(pen,runner);foreach(var x in new[]{-20,14})R(trim,x,5,3,6,1);}
        else {R(charcoal,-4,7,60,5,2);foreach(var x in new[]{-20,14}){E(tire,x,5.5f,5.5f);E(C(.62,.66,.72),x,5.5f,2.3f);R(tire,x,5.5f,3.5f,1,0,-time*MathF.PI*2/(.45f/Math.Max(.5f,speed)));}}
        R(colors[6],28,6,14,3.5f,1.5f);
        using(var p=new GraphicsPath()){Q(p,new(32,18),new(34,7),new(39,.5f));p.AddLine(39,.5f,35,.5f);Q(p,new(35,.5f),new(31,7),new(29,17));p.CloseFigure();using var b=new SolidBrush(colors[5]);using var edge=new Pen(colors[6],.8f);g.FillPath(b,p);g.DrawPath(edge,p);}
    }
}
