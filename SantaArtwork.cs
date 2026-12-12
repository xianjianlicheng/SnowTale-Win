using System.Drawing.Drawing2D;
namespace SnowTale.Windows;

// Source geometry: SnowScene+Festive.swift makeReindeer(withSanta: true).
internal static class SantaArtwork
{
    internal static void Draw(Graphics g,float time)
    {
        Color C(float r,float green,float b)=>Color.FromArgb((int)(r*255+.5f),(int)(green*255+.5f),(int)(b*255+.5f));
        var brown=C(.48f,.27f,.13f);var darkBrown=C(.34f,.18f,.09f);var mid=C(.41f,.22f,.11f);var antler=C(.24f,.12f,.06f);var belly=C(.76f,.56f,.35f);var cream=C(.90f,.76f,.56f);
        var red=C(.88f,.12f,.14f);var deep=C(.66f,.08f,.10f);var gold=C(.96f,.74f,.22f);var green=C(.12f,.48f,.25f);
        void E(Color c,float x,float y,float w,float h){using var brush=new SolidBrush(c);g.FillEllipse(brush,x-w/2,y-h/2,w,h);}
        void R(Color c,float x,float y,float w,float h,float radius=0,float angle=0)
        {
            var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle*180/MathF.PI);using var brush=new SolidBrush(c);
            if(radius==0)g.FillRectangle(brush,-w/2,-h/2,w,h);
            else {using var p=new GraphicsPath();var d=Math.Min(radius*2,Math.Min(w,h));p.AddArc(-w/2,-h/2,d,d,180,90);p.AddArc(w/2-d,-h/2,d,d,270,90);p.AddArc(w/2-d,h/2-d,d,d,0,90);p.AddArc(-w/2,h/2-d,d,d,90,90);p.CloseFigure();g.FillPath(brush,p);}
            g.Restore(state);
        }
        void Q(GraphicsPath p,PointF a,PointF c,PointF b)=>p.AddBezier(a,new(a.X+(c.X-a.X)*2/3,a.Y+(c.Y-a.Y)*2/3),new(b.X+(c.X-b.X)*2/3,b.Y+(c.Y-b.Y)*2/3),b);
        void Gift(float x,float y,float w,float h,Color color,Color ribbon){R(color,x,y,w,h,2);R(ribbon,x,y,4,h);R(ribbon,x,y,w,4);}
        var rig=g.Save();g.TranslateTransform(0,2.5f+2.5f*MathF.Sin(time*MathF.PI/.45f));g.RotateTransform(.04f*MathF.Sin(time*MathF.PI/.45f)*180/MathF.PI);
        E(Color.FromArgb(28,255,214,97),-10,8,240,92);
        var specs=new (float x,float y,float scale,Color color,float phase)[]{(12,-2,.82f,darkBrown,.10f),(34,9,.78f,mid,.04f),(84,4,.76f,darkBrown,.12f),(128,15,.74f,brown,0)};
        using(var reins=new GraphicsPath())
        {
            foreach(var d in specs){reins.StartFigure();Q(reins,new(-46,12),new((d.x-46)*.5f,d.y-6),new(d.x+28*d.scale,d.y+8*d.scale));}
            using var pen=new Pen(gold,1.6f);g.DrawPath(pen,reins);
        }
        for(var k=0;k<specs.Length;k++)
        {
            var d=specs[k];var saved=g.Save();g.TranslateTransform(d.x,d.y);g.ScaleTransform(d.scale,d.scale);
            using(var tail=new SolidBrush(cream))g.FillPolygon(tail,new PointF[]{new(-31,5),new(-47,13),new(-42,-2)});
            for(var i=0;i<4;i++)
            {
                var leg=g.Save();g.TranslateTransform(new[]{-24,-9,9,24}[i],-10);
                var a=MathF.Sin((time-d.phase-i*.025f)*MathF.PI/.17f)*(i%2==0?.72f:-.72f);g.RotateTransform(a*180/MathF.PI);R(d.color,0,-11,5,26,2);g.Restore(leg);
            }
            foreach(var bx in new[]{29,41}){R(antler,bx,33,3,24,1.5f,.12f);R(antler,bx-5,32,2.5f,13,1.2f,-.85f);R(antler,bx+5,38,2.5f,13,1.2f,.8f);R(antler,bx-5,44,2.5f,13,1.2f,-.75f);}
            E(d.color,-2,0,67,34);E(belly,1,-6,43,14);E(d.color,35,11,27,31);E(cream,28,24,9,14);R(red,25,4,11,22,4,-.35f);E(gold,31,-5,6.8f,6.8f);E(cream,50,5,25,14);E(antler,42,15,4.2f,4.2f);
            if(k==3){E(Color.FromArgb(71,red),63,6,16,16);E(red,63,6,8.8f,8.8f);}else E(darkBrown,62,6,5.6f,5.6f);
            g.Restore(saved);
        }
        using(var runner=new GraphicsPath()){runner.AddBezier(-132,-31,-112,-38,-64,-38,-42,-31);Q(runner,new(-42,-31),new(-22,-32),new(-24,-14));using var pen=new Pen(gold,5){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawPath(pen,runner);}
        foreach(var x in new[]{-108,-52})R(gold,x,-23,4,18,2);
        E(C(.56f,.36f,.18f),-102,18,34,34);Gift(-108,31,15,14,green,gold);Gift(-94,29,14,16,cream,red);
        using(var body=new GraphicsPath()){Q(body,new(-130,12),new(-88,4),new(-44,10));Q(body,new(-44,10),new(-36,-8),new(-34,-19));body.AddLine(-34,-19,-116,-19);Q(body,new(-116,-19),new(-129,-4),new(-130,12));body.CloseFigure();using var brush=new SolidBrush(red);g.FillPath(brush,body);}
        R(deep,-124,22,11,56,5.5f,-.14f);E(Color.FromArgb(71,0,0,0),-86,-12,78,18);
        var santa=g.Save();g.TranslateTransform(-66,20);
        E(red,-1,-2,32,30);R(Color.White,4,-2,5.5f,24,2.5f);E(Color.White,0,10,24,8);R(Color.FromArgb(26,26,26),-1,-6,28,5.5f,2);R(gold,4,-6,7.5f,6.5f,1.2f);
        E(C(.99f,.82f,.72f),1,16,21,21);E(Color.FromArgb(115,red),2.5f,14,5.2f,5.2f);E(Color.FromArgb(115,red),8.5f,14,5.2f,5.2f);
        E(Color.White,3,7,22,18);E(Color.White,5,2,14,11);E(Color.White,6,12,13,5);E(Color.White,2,21,4.5f,2);E(Color.White,7.5f,21,4.5f,2);E(Color.FromArgb(36,36,36),2.8f,18.5f,2.8f,2.8f);E(Color.FromArgb(36,36,36),7.5f,18.5f,2.8f,2.8f);E(red,7.8f,15.2f,4.8f,4.8f);
        using(var hat=new GraphicsPath()){hat.AddLine(-9,21,11,21);Q(hat,new(11,21),new(-2,38),new(-16,31));hat.CloseFigure();using var brush=new SolidBrush(red);g.FillPath(brush,hat);}
        R(Color.White,1,21,22,6,3);E(Color.White,-16,31,8,8);R(red,15,4,17,6.5f,3);E(Color.White,24,4,7.6f,7.6f);
        var arm=g.Save();g.TranslateTransform(-4,8);g.RotateTransform((.035f+.215f*MathF.Sin(time*MathF.PI/.42f))*180/MathF.PI);R(red,-6,6,15,6,3);E(Color.White,-13,11,7,7);g.Restore(arm);g.Restore(santa);
        R(gold,-86,9,86,5.5f,2.8f);R(Color.FromArgb(217,255,240,184),-84,10.5f,68,2.5f,1.2f);g.Restore(rig);
    }
}
