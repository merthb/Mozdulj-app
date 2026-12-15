using Microsoft.Maui.Graphics;

namespace Mozdulj.Maui.Pages;

/// <summary>Quiet elapsed-time indicator, intentionally not a breathing pacer.</summary>
internal sealed class RelaxationRing : IDrawable
{
    public double Fraction {get;set;}
    public void Draw(ICanvas canvas,RectF dirtyRect)
    {
        float x=dirtyRect.Center.X,y=dirtyRect.Center.Y;
        float radius=Math.Min(dirtyRect.Width,dirtyRect.Height)/2-12;
        if(radius<=0)return;
        canvas.FillColor=UI.Lavender;
        canvas.FillCircle(x,y,radius-13);
        const int steps=120;
        for(int i=0;i<steps;i++)
        {
            double angle=2*Math.PI*i/steps-Math.PI/2;
            canvas.FillColor=i<Math.Clamp(Fraction,0,1)*steps?UI.Purple:UI.Outline;
            canvas.FillCircle(x+(float)Math.Cos(angle)*radius,y+(float)Math.Sin(angle)*radius,2.1f);
        }
    }
}
