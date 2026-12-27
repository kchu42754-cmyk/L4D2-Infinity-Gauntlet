using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
class IconMaker{
    static void Main(){
        int[] sizes={16,24,32,48,64,128,256};var pngs=new List<byte[]>();
        foreach(int n in sizes)using(var bitmap=new Bitmap(n,n))
        using(var g=Graphics.FromImage(bitmap)){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(n/100f,n/100f);
            PointF[] outline={new PointF(50,1),new PointF(94,25),new PointF(94,75),new PointF(50,99),new PointF(6,75),new PointF(6,25)};
            using(var b=new LinearGradientBrush(new Point(32,0),new Point(61,95),Color.FromArgb(255,233,170),Color.FromArgb(160,79,20)))g.FillPolygon(b,outline);
            g.TranslateTransform(50,50);g.ScaleTransform(.86f,.86f);g.TranslateTransform(-50,-50);
            using(var b=new SolidBrush(Color.FromArgb(33,19,22)))g.FillPolygon(b,outline);
            Color[] colors={Color.FromArgb(238,157,65),Color.FromArgb(233,75,51),Color.FromArgb(85,164,251),Color.FromArgb(186,114,239),Color.FromArgb(41,194,132),Color.FromArgb(255,208,75)};
            for(int i=0;i<6;i++){
                var a=outline[i];var b=outline[(i+1)%6];PointF mid=new PointF((a.X+b.X)/2,(a.Y+b.Y)/2);
                using(var pen=new Pen(colors[i],5.25f))g.DrawLine(pen, (mid.X-50)*.64f+50,(mid.Y-50)*.64f+50, (mid.X-50)*.85f+50,(mid.Y-50)*.85f+50);
            }
            g.TranslateTransform(50,50);g.ScaleTransform(.49f,.49f);g.TranslateTransform(-50,-50);
            using(var b=new LinearGradientBrush(new Point(31,2),new Point(60,96),Color.FromArgb(255,255,223),Color.FromArgb(238,144,39)))g.FillPolygon(b,outline);
            g.FillPolygon(Brushes.LemonChiffon,new PointF[]{outline[0],outline[5],new PointF(50,53),outline[1]});
            using(var b=new SolidBrush(Color.FromArgb(202,114,22)))g.FillPolygon(b,new PointF[]{outline[3],outline[2],outline[1],new PointF(50,53)});
            using(var ms=new MemoryStream()){bitmap.Save(ms,ImageFormat.Png);pngs.Add(ms.ToArray());}
        }
        using(var w=new BinaryWriter(File.Create("gem.ico"))){
            w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)pngs.Count);int at=6+pngs.Count*16;
            for(int i=0;i<pngs.Count;i++){
                w.Write((byte)sizes[i]);w.Write((byte)sizes[i]);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(pngs[i].Length);w.Write(at);at+=pngs[i].Length;
            }
            foreach(var img in pngs)w.Write(img);
        }
    }
}
