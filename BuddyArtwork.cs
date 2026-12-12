using System.Drawing.Drawing2D;

namespace SnowTale.Windows;

// Geometry and colors transcribed from Sources/SnowScene+Buddies.swift:115–385.
// Coordinates stay in SpriteKit's upward-positive, foot-origin coordinate space.
internal static class BuddyArtwork
{
    private static Color C(double r,double g,double b,double a=1)=>Color.FromArgb((int)Math.Round(a*255),(int)Math.Round(r*255),(int)Math.Round(g*255),(int)Math.Round(b*255));
    private static readonly Color Red=C(.88,.16,.22), Green=C(.16,.62,.34), Gold=C(.98,.80,.26), Dark=C(.12,.12,.12), Cheek=C(1,.62,.70,.74);
    internal static void Draw(Graphics g,int kind,float time)
    {
        void E(Color c,float x,float y,float w,float h,float angle=0)
        {
            var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle*180/MathF.PI);
            using var b=new SolidBrush(c);g.FillEllipse(b,-w/2,-h/2,w,h);g.Restore(state);
        }
        void Dot(Color c,float x,float y,float r)=>E(c,x,y,r*2,r*2);
        void R(Color c,float x,float y,float w,float h,float radius,float angle=0)
        {
            var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle*180/MathF.PI);
            using var b=new SolidBrush(c);using var path=new GraphicsPath();
            var d=Math.Min(Math.Min(w,h),radius*2);
            path.AddArc(-w/2,-h/2,d,d,180,90);path.AddArc(w/2-d,-h/2,d,d,270,90);path.AddArc(w/2-d,h/2-d,d,d,0,90);path.AddArc(-w/2,h/2-d,d,d,90,90);path.CloseFigure();g.FillPath(b,path);g.Restore(state);
        }
        void Poly(Color c,params PointF[] points){using var b=new SolidBrush(c);g.FillPolygon(b,points);}
        void Quad(GraphicsPath p,PointF a,PointF control,PointF b)=>p.AddBezier(a,new(a.X+(control.X-a.X)*2/3,a.Y+(control.Y-a.Y)*2/3),new(b.X+(control.X-b.X)*2/3,b.Y+(control.Y-b.Y)*2/3),b);
        void Hat(Color color,bool elf=false)
        {
            using var path=new GraphicsPath();
            if(elf){Quad(path,new(-8,6),new(-2,18),new(-10,19));Quad(path,new(-10,19),new(4,15),new(8,6));}
            else {Quad(path,new(-7,8),new(-3,19),new(-9,20));Quad(path,new(-9,20),new(3,16),new(7,8));}
            path.CloseFigure();using var b=new SolidBrush(color);g.FillPath(b,path);
        }
        void Smile(float x,float y,float endX,float controlY,Color c,float width)
        {
            using var p=new GraphicsPath();Quad(p,new(x,y),new((x+endX)/2,controlY),new(endX,y));using var pen=new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawPath(pen,p);
        }
        var white=C(.99,.99,.99);var sway=MathF.Sin(time*8)*.18f;
        var origin=g.Save();
        switch(kind)
        {
            case 0:
                var fur=C(.98,.98,.98);var shade=C(.89,.92,.97);var ear=C(.93,.81,.68);
                E(shade,-13,17,9,12,.45f+sway);E(shade,-6,3,8,5);E(fur,-1,10,22,17);E(fur,6,3,8,5);E(fur,10,9,8,5.5f);
                R(Red,2,17,17,5,2.5f);R(Green,-4,13,4.5f,9,2,.22f);
                g.TranslateTransform(3,24);E(ear,-10.5f,0,7.5f,11,.24f);E(ear,10.5f,0,7.5f,11,-.24f);E(fur,0,0,22,19);
                Dot(Cheek,-3.5f,-2.2f,2.4f);Dot(Cheek,8.5f,-2.2f,2.4f);Dot(Dark,.2f,1.5f,1.5f);Dot(Dark,6.8f,1.5f,1.5f);E(Dark,4,-.6f,3.4f,2.4f);
                Hat(Red);R(fur,0,8,17,4.5f,2.2f);Dot(fur,-9.5f,20,3.2f);break;
            case 1:
                var navy=C(.14,.21,.36);var orange=C(.98,.58,.14);
                E(orange,-4,2,8,4);E(navy,0,15,24,26);E(white,2,13,16,18);E(orange,6,2,8,4);E(navy,10,13,7,13,-.35f+sway);
                R(Red,1,22,19,4.5f,2.2f);R(Gold,-4,17,4.5f,8,1.8f);
                g.TranslateTransform(1,29);E(navy,0,0,20,18);E(white,2.5f,-1.5f,15,12);Dot(Cheek,-1.5f,-2.5f,2.1f);Dot(Cheek,7.5f,-2.5f,2.1f);Dot(Dark,.5f,1,1.4f);Dot(Dark,6.5f,1,1.4f);
                Poly(orange,new(5,-.8f),new(11.5f,-2.2f),new(5,-3.8f));Dot(Red,-9,1,4.2f);break;
            case 2:
                var caramel=C(.58,.34,.18);var cream=C(.93,.82,.66);var antler=C(.92,.78,.42);
                Dot(cream,-11,13,4.2f);E(Dark,-6,3,6,6.5f);E(caramel,-1,11,23,17);E(cream,1,9,13,9);E(Dark,6,3,6,6.5f);E(caramel,10,8,6.5f,5.5f);
                R(Green,2,18,15,4,2);Dot(Gold,7,15.5f,3);
                g.TranslateTransform(3,25);foreach(var sign in new[]{-1,1}){R(antler,sign*5,12,2.8f,12,1.4f,sign*-.25f);R(antler,sign*7.5f,14,2.2f,6,1.1f,sign*-.8f);}
                E(caramel,0,0,20,18);E(cream,5,-3,12,9);Dot(Dark,.5f,2,1.5f);Dot(Dark,6.8f,2,1.5f);Dot(Red,9.5f,-1.2f,3);break;
            case 3:
                var cookie=C(.72,.43,.21);
                E(cookie,-5,4,8,7);E(cookie,0,12,21,19);E(cookie,5,4,8,7);Dot(Red,2,14,2.2f);Dot(Green,2,8.5f,2.2f);E(Green,2,19,10,5);Dot(Red,2,19,2);E(cookie,11,13,8,5.5f);R(white,12.5f,13,2.2f,5,1);
                g.TranslateTransform(1,27);E(cookie,0,0,20,18);E(white,0,7.5f,14,5);Dot(Cheek,-2.5f,-2,2.1f);Dot(Cheek,7.5f,-2,2.1f);Dot(white,0,1.5f,1.5f);Dot(white,6,1.5f,1.5f);Dot(Dark,.4f,1.5f,.8f);Dot(Dark,6.4f,1.5f,.8f);Smile(0,-3.2f,6.5f,-6.2f,white,1.6f);break;
            case 4:
                var bear=C(.98,.99,1);var blue=C(.85,.91,.97);
                Dot(blue,-11,12,4.5f);E(blue,-6,3.5f,9,6.5f);E(bear,0,11,24,19);E(bear,6,3.5f,9,6.5f);E(bear,11,11,8,6);R(Red,1,19,19,5,2.5f);R(Red,-4,14,4.5f,9,2,.18f);
                g.TranslateTransform(2,26);foreach(var sign in new[]{-1,1}){Dot(bear,sign*8.5f,7.5f,4.2f);Dot(blue,sign*8.5f,7.5f,2.2f);}
                E(bear,0,0,22,19);E(blue,3.5f,-2.2f,11,8);Dot(Cheek,-3.2f,-2,2.3f);Dot(Cheek,8.5f,-2,2.3f);Dot(Dark,.2f,1.6f,1.5f);Dot(Dark,6.8f,1.6f,1.5f);E(Dark,4.2f,-.8f,3.8f,2.8f);
                using(var path=new GraphicsPath()){Quad(path,new(-7,7),new(0,19),new(7,7));path.CloseFigure();using var b=new SolidBrush(Green);g.FillPath(b,path);}
                R(Gold,0,7.2f,15,3.8f,1.8f);Dot(bear,0,15.5f,3.2f);break;
            case 5:
                var skin=C(.99,.85,.74);var boots=C(.36,.20,.12);
                E(boots,-4.5f,2.5f,8,4.5f);Poly(Green,new(-10,5),new(-7,20),new(7,20),new(10,5));E(boots,5.5f,2.5f,8.5f,4.5f);R(Dark,0,11,17,3.2f,1);R(Gold,1.5f,11,4.5f,4.2f,.8f);E(Red,0,19,18,6);E(Green,9,14,7.5f,4.5f);Dot(Red,12.5f,14,2.6f);
                g.TranslateTransform(.5f,27);foreach(var sign in new[]{-1,1})Poly(skin,new(sign*7,-1),new(sign*13.5f,3),new(sign*7,3.5f));
                E(skin,0,0,18,16.5f);Dot(Cheek,-2.8f,-2,2);Dot(Cheek,6.6f,-2,2);Dot(Dark,-.6f,1.2f,1.4f);Dot(Dark,5,1.2f,1.4f);Smile(0,-2.8f,5,-5.2f,Dark,1.3f);
                Hat(Green,true);R(Red,0,6.5f,17,4,2);Dot(Gold,-10.5f,19,2.7f);break;
        }
        g.Restore(origin);
    }
}
