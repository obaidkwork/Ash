using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Ash;

// A four-cell, masked entry control shared by the full-window lock, setup and PIN verification.
internal sealed class PinEntry:StackPanel
{
    readonly PasswordBox[] boxes=new PasswordBox[4];
    public string Value=>string.Concat(boxes.Select(x=>x.Password));
    public event EventHandler? SubmitRequested;
    // Fired once per completed typing/paste operation, never by clearing or setup.
    public event EventHandler? Completed;
    public PinEntry(string label)
    {
        Orientation=Orientation.Horizontal;HorizontalAlignment=HorizontalAlignment.Center;
        for(int i=0;i<4;i++)
        {
            int index=i;
            var box=new PasswordBox{MaxLength=1,PasswordChar='●',Width=49,Height=54,FontSize=21,
                HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,
                Background=AshTheme.Paint("#17191f"),Foreground=AshTheme.Paint("#efeff5"),BorderBrush=AshTheme.Paint("#42454e"),BorderThickness=new Thickness(1),
                Margin=new Thickness(i==0?0:7,0,0,0),Padding=new Thickness(0),Template=CellTemplate(),FocusVisualStyle=AshVisuals.KeyboardCue};
            System.Windows.Automation.AutomationProperties.SetName(box,$"{label}, digit {i+1}");
            boxes[i]=box;Children.Add(box);
            box.PreviewTextInput+=(_,e)=>{
                e.Handled=true;
                if(e.Text.Length!=1||e.Text[0]<'0'||e.Text[0]>'9')return;
                box.Password=e.Text;
                if(index<3)boxes[index+1].Focus();
                NotifyCompletion();
            };
            box.PreviewKeyDown+=(_,e)=>{
                if(e.Key==Key.Back)
                {
                    e.Handled=true;
                    if(box.Password.Length>0)box.Clear();
                    else if(index>0){boxes[index-1].Clear();boxes[index-1].Focus();}
                }
                else if(e.Key==Key.Delete){e.Handled=true;box.Clear();}
                else if(e.Key==Key.Left&&index>0){e.Handled=true;boxes[index-1].Focus();}
                else if(e.Key==Key.Right&&index<3){e.Handled=true;boxes[index+1].Focus();}
                else if(e.Key==Key.Enter){e.Handled=true;SubmitRequested?.Invoke(this,EventArgs.Empty);}
            };
            DataObject.AddPastingHandler(box,(_,e)=>{
                e.CancelCommand();try
                {
                    if(!e.DataObject.GetDataPresent(DataFormats.UnicodeText))return;
                    var value=e.DataObject.GetData(DataFormats.UnicodeText) as string;
                    if(string.IsNullOrEmpty(value)||value.Length>4||!value.All(c=>c is >= '0' and <= '9'))return;
                    int start=value.Length==4?0:index;
                    for(int j=0;j<value.Length&&start+j<4;j++)boxes[start+j].Password=value[j].ToString();
                    boxes[Math.Min(3,start+value.Length)].Focus();
                    NotifyCompletion();
                }catch(System.Runtime.InteropServices.COMException){}
            });
        }
    }
    void NotifyCompletion(){if(SpacePin.Valid(Value))Completed?.Invoke(this,EventArgs.Empty);}
    public void Clear(){foreach(var box in boxes)box.Clear();}
    public void FocusFirst(){if(IsVisible)boxes[0].Focus();}
    static ControlTemplate CellTemplate()
    {
        var root=new FrameworkElementFactory(typeof(Border));root.Name="Cell";
        root.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));
        foreach(var p in new[]{Border.BackgroundProperty,Border.BorderBrushProperty,Border.BorderThicknessProperty})
            root.SetBinding(p,new System.Windows.Data.Binding(p.Name){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});
        var host=new FrameworkElementFactory(typeof(ScrollViewer));host.Name="PART_ContentHost";
        host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Hidden);
        host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Hidden);
        host.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);
        host.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        host.SetValue(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Center);
        root.AppendChild(host);
        var template=new ControlTemplate(typeof(PasswordBox)){VisualTree=root};
        var active=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};
        active.Setters.Add(new Setter(Border.BorderBrushProperty,new DynamicResourceExtension(AshTheme.Resource("#b0a0ff")),"Cell"));template.Triggers.Add(active);
        return template;
    }
}
