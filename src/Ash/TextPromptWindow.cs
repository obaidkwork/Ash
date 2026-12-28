using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace Ash;
internal sealed class TextPromptWindow:AshDialog
{
    readonly TextBox field=new();
    public string Result=>this.field.Text;
    public TextPromptWindow(Window owner,string title,string label,string initial):base(owner,title,"",400,304)
    {
        Body.Children.Add(Caption(label.ToUpperInvariant()));
        field.Text=initial;field.Background=B("#17191f");field.Foreground=B("#efeff5");field.BorderBrush=B("#42454e");field.BorderThickness=new Thickness(1);field.Padding=new Thickness(10,8,10,8);field.Height=38;
        System.Windows.Automation.AutomationProperties.SetName(field,label);Body.Children.Add(field);
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        var save=Button("Save",()=>DialogResult=true);save.IsDefault=true;SetFooter(cancel,save);
        Loaded+=(_,_)=>{field.Focus();field.SelectAll();};
    }
}
