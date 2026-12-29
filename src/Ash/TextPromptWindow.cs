using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Ash;

internal sealed class TextPromptWindow:AshDialog
{
    readonly TextBox field;
    public string Result=>this.field.Text;

    // Keep the native TextBox edit surface, selection, caret and horizontal
    // scrolling. Center the editable line with enough breathing room at high DPI.
    internal static TextBox Input(string label,string initial="",int maxLength=8192)
    {
        var input=new TextBox
        {
            Text=initial,MaxLength=maxLength,MinHeight=42,VerticalContentAlignment=VerticalAlignment.Center,
            HorizontalContentAlignment=HorizontalAlignment.Stretch,FontSize=13,
            Background=B("#17191f"),Foreground=B("#efeff5"),CaretBrush=B("#efeff5"),
            SelectionBrush=B("#b0a0ff"),SelectionOpacity=.35,BorderBrush=B("#42454e"),
            BorderThickness=new Thickness(1),Padding=new Thickness(12,5,12,5),
            HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,
            TextWrapping=TextWrapping.NoWrap,AcceptsReturn=false,AcceptsTab=false
        };
        System.Windows.Automation.AutomationProperties.SetName(input,label);
        return input;
    }

    internal static void FocusAfterShow(Window dialog,TextBox input)
    {
        // Loaded can precede activation when a context menu has just closed.
        // Focus the edit control after the dialog is actually rendered.
        dialog.ContentRendered+=(_,_)=>dialog.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>{
            if(!dialog.IsVisible)return;
            if(!input.IsKeyboardFocusWithin)Keyboard.Focus(input);
            input.SelectAll();
        }));
    }

    public TextPromptWindow(Window owner,string title,string label,string initial):base(owner,title,"",400,280)
    {
        Body.Children.Add(Caption(label.ToUpperInvariant()));
        field=Input(label,initial);Body.Children.Add(field);
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        var save=Button("Save",()=>DialogResult=true);save.IsDefault=true;SetFooter(cancel,save);
        FocusAfterShow(this,field);
    }
}

internal sealed class ShortcutInputWindow:AshDialog
{
    readonly TextBox name=TextPromptWindow.Input("Name","",160);
    readonly TextBox address=TextPromptWindow.Input("Web address");
    readonly TextBlock feedback=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0),MinHeight=16};
    public Shortcut? Result{get;private set;}

    public ShortcutInputWindow(Window owner,string heading):base(owner,heading,"Choose a name and website address.",432,372)
    {
        Body.Children.Add(Caption("NAME"));Body.Children.Add(name);
        var urlLabel=Caption("WEB ADDRESS");urlLabel.Margin=new Thickness(0,15,0,6);
        Body.Children.Add(urlLabel);Body.Children.Add(address);
        Body.Children.Add(Detail("Example: https://example.org or example.org"));
        feedback.Foreground=B("#ff7779");Body.Children.Add(feedback);
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        var save=Button("Add",Submit);save.Background=B("#393646");save.IsDefault=true;
        SetFooter(cancel,save);
        name.TextChanged+=(_,_)=>feedback.Text="";
        address.TextChanged+=(_,_)=>feedback.Text="";
        name.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Keyboard.Focus(address);}};
        TextPromptWindow.FocusAfterShow(this,name);
    }

    void Submit()
    {
        var title=name.Text.Trim();
        if(title.Length==0||title.Any(char.IsControl))
        {
            feedback.Text="Enter a name for your shortcut.";Keyboard.Focus(name);return;
        }
        var shortcut=ShortcutInput.Create(name.Text,address.Text);
        if(shortcut==null)
        {
            feedback.Text="Enter a valid HTTP or HTTPS website address.";Keyboard.Focus(address);return;
        }
        Result=shortcut;DialogResult=true;
    }
}
