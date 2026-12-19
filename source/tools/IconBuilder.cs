// csc /nologo /r:System.Drawing.dll IconBuilder.cs
// IconBuilder.exe <built GHBDTN.exe> <app.ico> <preview.png>
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
class IconBuilder {
 static byte[] Dib(Bitmap image){
  int size=image.Width,stride=((size+31)/32)*4;
  using(var memory=new MemoryStream())using(var writer=new BinaryWriter(memory)){
   writer.Write(40);writer.Write(size);writer.Write(size*2);writer.Write((ushort)1);writer.Write((ushort)32);
   writer.Write(0);writer.Write(size*size*4+stride*size);for(int n=0;n<4;n++)writer.Write(0);
   for(int y=size-1;y>=0;y--)for(int x=0;x<size;x++){var p=image.GetPixel(x,y);writer.Write(p.B);writer.Write(p.G);writer.Write(p.R);writer.Write(p.A);}
   for(int y=size-1;y>=0;y--){var mask=new byte[stride];for(int x=0;x<size;x++)if(image.GetPixel(x,y).A==0)mask[x/8]|=(byte)(0x80>>(x%8));writer.Write(mask);}return memory.ToArray();
  }
 }
 static void Main(string[] args){
  var assembly=Assembly.LoadFile(Path.GetFullPath(args[0]));var draw=assembly.GetType("LayoutFlow.Icons").GetMethod("Logo",BindingFlags.Static|BindingFlags.NonPublic);
  int[] sizes={16,20,24,32,40,48,64,128,256};var frames=new List<byte[]>();var images=new List<Bitmap>();
  foreach(int size in sizes){var bitmap=new Bitmap(size,size,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(bitmap)){g.Clear(Color.Transparent);draw.Invoke(null,new object[]{g,new Rectangle(0,0,size,size)});}images.Add(bitmap);
   if(size==256){using(var stream=new MemoryStream()){bitmap.Save(stream,ImageFormat.Png);frames.Add(stream.ToArray());}}else frames.Add(Dib(bitmap));
  }
  using(var stream=File.Create(args[1]))using(var writer=new BinaryWriter(stream)){writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){writer.Write((byte)(sizes[i]==256?0:sizes[i]));writer.Write((byte)(sizes[i]==256?0:sizes[i]));writer.Write((byte)0);writer.Write((byte)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(frames[i].Length);writer.Write(offset);offset+=frames[i].Length;}foreach(var frame in frames)writer.Write(frame);
  }
  using(var preview=new Bitmap(680,320))using(var g=Graphics.FromImage(preview))using(var font=new Font("Segoe UI",10)){
   g.Clear(Color.FromArgb(247,249,253));using(var dark=new SolidBrush(Color.FromArgb(24,31,45)))g.FillRectangle(dark,0,160,680,160);
   g.DrawImageUnscaled(images[8],16,32);int x=292;for(int i=0;i<7;i++){int y=90-images[i].Height/2;g.DrawImageUnscaled(images[i],x,y);g.DrawImageUnscaled(images[i],x,y+160);g.DrawString(sizes[i]+" px",font,Brushes.SlateGray,x,122);g.DrawString(sizes[i]+" px",font,Brushes.WhiteSmoke,x,282);x+=images[i].Width+17;}
   preview.Save(args[2],ImageFormat.Png);
  }foreach(var bitmap in images)bitmap.Dispose();Console.WriteLine("9 RGBA icon frames: 16–256 px; DIB + PNG 256.");
 }
}
