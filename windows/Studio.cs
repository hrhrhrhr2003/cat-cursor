using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Image = System.Windows.Controls.Image;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;
using Skin = global::Style;

/// The window where you pick, change and make characters.
sealed class Studio : Window
{
    static readonly Brush Gold = B("E5B437"), Page = B("E8E8E8"), Card = B("F5F5F3"), Soft = B("6B6B6B");
    static Brush B(string hex) { var c = Skin.Rgb(hex); var b = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B)); b.Freeze(); return b; }
    static readonly ResourceDictionary Look = (ResourceDictionary)XamlReader.Parse(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border Margin='-2' CornerRadius='15' BorderThickness='2' BorderBrush='#1D1D1F'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='pill' TargetType='Button'>
    <Setter Property='Background' Value='#F5F5F3'/><Setter Property='Foreground' Value='#111111'/><Setter Property='FontSize' Value='12.5'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='14' Height='28' Padding='13,0'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='.82'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='.6'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='tile' TargetType='Button'>
    <Setter Property='Background' Value='#F5F5F3'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Background='{TemplateBinding Background}' CornerRadius='12' Padding='4,6'><ContentPresenter/></Border></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='switch' TargetType='CheckBox'>
    <Setter Property='FontWeight' Value='SemiBold'/><Setter Property='FontSize' Value='13'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <StackPanel Orientation='Horizontal' Background='Transparent'><ContentPresenter VerticalAlignment='Center' Margin='0,0,9,0'/>
        <Border x:Name='t' Width='46' Height='26' CornerRadius='13' Background='#B9B9B9'><Ellipse x:Name='k' Width='22' Height='22' Fill='White' HorizontalAlignment='Left' Margin='2,0'/></Border></StackPanel>
      <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Background' Value='#E5B437'/><Setter TargetName='k' Property='HorizontalAlignment' Value='Right'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='part' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='IsTabStop' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent' Height='22'><Border Background='{TemplateBinding Background}' Height='4' CornerRadius='2'/></Border></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='Slider'>
    <Setter Property='Height' Value='22'/><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Track x:Name='PART_Track'>
      <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Background='#E5B437' Style='{StaticResource part}'/></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Background='#D5D5D3' Style='{StaticResource part}'/></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb Width='18' Height='18'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='White' Stroke='#BDBDBB' StrokeThickness='1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    </Track><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>");

    readonly Model model; readonly Animator anim = new Animator(); Act act = Act.idle; bool bones, filling; int tab;
    readonly Image stage = new Image { Stretch = Stretch.Fill }, badge = new Image { Width = 32, Height = 32 };
    readonly StackPanel side = new StackPanel { Margin = new Thickness(14) }, gallery = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 0, 20, 14) };
    readonly ScrollViewer shelf = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled }, panel = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly CheckBox power; readonly Button bone, delete, tabStyle, tabCursor; readonly Dictionary<Act, Button> moves = new Dictionary<Act, Button>();
    WriteableBitmap frame; Surface canvas; TimeSpan last; string shown = "", listed = "", form = "";

    public Studio(Model m, int firstTab = 0)
    {
        model = m; tab = firstTab; Resources = Look; Title = "Cat Cursor"; Width = 980; Height = 780; MinWidth = 880; MinHeight = 700; Background = Page; FontFamily = new FontFamily("Segoe UI"); FontSize = 13; UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = Math.Max(980, SystemParameters.WorkArea.Width);

        power = new CheckBox { Style = (System.Windows.Style)Look["switch"], VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(power, "Cat cursor");
        power.Click += (o, e) => model.Toggle(power.IsChecked == true);
        var head = new DockPanel { Margin = new Thickness(20, 14, 20, 6) }; DockPanel.SetDock(power, Dock.Right); head.Children.Add(power); head.Children.Add(badge);
        head.Children.Add(new TextBlock { Text = "Cat Cursor", FontSize = 17, FontWeight = FontWeights.Bold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });

        // The big preview
        var view = new Canvas { Width = 436, Height = 326, ClipToBounds = true, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.SizeWE, HorizontalAlignment = HorizontalAlignment.Center };
        var floor = new Ellipse { Width = 300, Height = 126, Fill = new SolidColorBrush(Color.FromArgb(14, 0, 0, 0)) }; Canvas.SetLeft(floor, 68); Canvas.SetTop(floor, 174); view.Children.Add(floor);
        stage.Width = 436; stage.Height = 400; Canvas.SetTop(stage, -57); view.Children.Add(stage);
        double grab = 0; view.MouseLeftButtonDown += (o, e) => { grab = e.GetPosition(view).X; view.CaptureMouse(); }; view.MouseLeftButtonUp += (o, e) => view.ReleaseMouseCapture();
        view.MouseMove += (o, e) => { if (!view.IsMouseCaptured) return; double x = e.GetPosition(view).X; anim.heading = M.wrapAngle(anim.heading + (float)(x - grab) * 0.014f); grab = x; };
        bone = Pill("Show bones", () => { bones = !bones; bone.Background = bones ? Gold : Card; });
        var corner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        corner.Children.Add(new TextBlock { Text = "Drag to turn", FontSize = 11.5, Foreground = Soft, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }); corner.Children.Add(bone);
        var top = new Grid { Height = 326 }; top.Children.Add(view); top.Children.Add(corner);
        var wrap = new Rows { Margin = new Thickness(0, 12, 0, 0) };
        foreach (Act a in Enum.GetValues(typeof(Act))) { var b = Pill(Acts.Labels[(int)a], () => { Play(a); model.Sound(a); }); b.Margin = new Thickness(3); moves[a] = b; wrap.Children.Add(b); }
        var left = new StackPanel(); left.Children.Add(top); left.Children.Add(wrap);

        // Style and cursor settings
        tabStyle = Pill("Style", () => Tab(0)); tabCursor = Pill("Cursor", () => Tab(1));
        var tabs = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 10) }; tabStyle.Margin = new Thickness(0, 0, 3, 0); tabCursor.Margin = new Thickness(3, 0, 0, 0); tabs.Children.Add(tabStyle); tabs.Children.Add(tabCursor);
        panel.Content = side; var card = new Border { Background = Card, CornerRadius = new CornerRadius(14), Child = panel, Padding = new Thickness(0, 4, 2, 4) };
        var right = new DockPanel { Width = 310, Margin = new Thickness(18, 0, 0, 0) }; DockPanel.SetDock(tabs, Dock.Top); right.Children.Add(tabs); right.Children.Add(card);
        var mid = new DockPanel { Margin = new Thickness(20, 0, 20, 0) }; DockPanel.SetDock(right, Dock.Right); mid.Children.Add(right); mid.Children.Add(left);

        // The shelf of styles
        delete = Pill("Delete", AskDelete);
        var bar = new DockPanel { Margin = new Thickness(20, 12, 20, 8), LastChildFill = false };
        bar.Children.Add(new TextBlock { Text = "Styles", FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        foreach (var b in new[] { delete, Pill("Copy this style", model.Duplicate), Pill("Surprise me", () => model.Add(Skin.Surprise())) }) { b.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); bar.Children.Add(b); }
        shelf.Content = gallery; shelf.PreviewMouseWheel += (o, e) => { shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset - e.Delta); e.Handled = true; };
        var foot = new StackPanel(); foot.Children.Add(bar); foot.Children.Add(shelf);

        var all = new DockPanel(); DockPanel.SetDock(head, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); all.Children.Add(head); all.Children.Add(foot); all.Children.Add(mid); Content = all;
        Play(Act.idle); Tab(tab); Refresh();
        model.Changed += Refresh; model.Toggled += Refresh; CompositionTarget.Rendering += Tick;
        Closed += (o, e) => { model.Changed -= Refresh; model.Toggled -= Refresh; CompositionTarget.Rendering -= Tick; canvas?.Dispose(); model.Save(); };
    }

    static Button Pill(string t, Action a) { var b = new Button { Content = t, Style = (System.Windows.Style)Look["pill"] }; b.Click += (o, e) => a(); return b; }
    void Play(Act a) { moves[act].Background = Card; act = a; moves[a].Background = Gold; anim.play(a, true); }
    void Tab(int i) { tab = i; tabStyle.Background = i == 0 ? Gold : Card; tabCursor.Background = i == 1 ? Gold : Card; form = ""; Fill(); panel.ScrollToTop(); }

    void Tick(object o, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime; if (now == last || WindowState == WindowState.Minimized) return;
        float dt = last == TimeSpan.Zero ? 1 / 60f : M.clamp((float)(now - last).TotalSeconds, 0.001f, 0.05f); last = now;
        anim.gait = act == Act.run ? 2.7f : 1.5f; anim.step(dt);
        if (act.Duration() != null && anim.finished) Play(Act.idle);
        double z = 436 / 240.0 * VisualTreeHelper.GetDpi(this).DpiScaleX; int w = (int)(240 * z), h = (int)(220 * z);
        if (canvas == null || canvas.w != w) { canvas?.Dispose(); canvas = new Surface(w, h); frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null); stage.Source = frame; }
        Still.Live(canvas, anim, model.Current, (float)z, 0, 0, bones);
        Native.GdiFlush(); frame.WritePixels(new Int32Rect(0, 0, w, h), canvas.bits, w * h * 4, w * 4);
    }

    static readonly Dictionary<string, BitmapSource> thumbs = new Dictionary<string, BitmapSource>();
    static BitmapSource Source(System.Drawing.Bitmap b)
    {
        using (b)
        {
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try { var s = BitmapSource.Create(b.Width, b.Height, 96, 96, PixelFormats.Pbgra32, null, d.Scan0, d.Stride * d.Height, d.Stride); s.Freeze(); return s; } finally { b.UnlockBits(d); }
        }
    }
    public static System.Drawing.Bitmap ThumbPicture(Style s, int px) => Still.Image(s, heading: -2.2f, scale: px / (s.animal == Animal.picture ? 136f : 142f) + 0.0001f, crop: s.animal == Animal.picture ? new System.Drawing.RectangleF(52, 40, 136, 136) : new System.Drawing.RectangleF(52, 38, 142, 142));
    static BitmapSource Thumb(Style s)
    {
        if (thumbs.TryGetValue(s.Key, out var hit)) return hit;
        if (thumbs.Count > 150) thumbs.Clear();
        return thumbs[s.Key] = Source(ThumbPicture(s, 144));
    }

    void Refresh()
    {
        var s = model.Current; power.IsChecked = model.set.enabled; power.Content = model.set.enabled ? "On" : "Off";
        delete.Visibility = s.IsBuiltin ? Visibility.Collapsed : Visibility.Visible; bone.IsEnabled = s.animal != Animal.picture;
        if (shown != s.Key) { shown = s.Key; badge.Source = Source(Still.Head(s, 64)); }
        var list = model.custom.AsEnumerable().Reverse().Concat(Skin.Builtins).ToList(); string now = s.id + string.Join("\n", list.Select(x => x.Key));
        if (listed != now)
        {
            listed = now; gallery.Children.Clear(); Button on = null;
            foreach (var x in list)
            {
                var c = new StackPanel { Width = 78 }; c.Children.Add(new Image { Source = Thumb(x), Width = 72, Height = 72 });
                c.Children.Add(new TextBlock { Text = x.name, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = x.id == s.id ? FontWeights.Bold : FontWeights.Normal });
                var b = new Button { Content = c, Style = (System.Windows.Style)Look["tile"], Margin = new Thickness(0, 0, 8, 0), Background = x.id == s.id ? B("E7D093") : Card }; AutomationProperties.SetName(b, x.name);
                string id = x.id; b.Click += (o, e) => model.Select(id); gallery.Children.Add(b); if (x.id == s.id) on = b;
            }
            on?.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (on.IsDescendantOf(shelf)) on.BringIntoView(); }));
        }
        Fill();
    }
    void AskDelete()
    {
        var s = model.Current;
        if (System.Windows.MessageBox.Show(this, "Delete “" + s.name + "”? You can't get it back.", "Delete style", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) == MessageBoxResult.OK) model.Remove(s);
    }

    // ---- the form on the right. It is only rebuilt when different rows are needed, so typing keeps its place.
    readonly List<Action<Style>> updates = new List<Action<Style>>();
    void Fill()
    {
        var s = model.Current;
        string need = tab == 1 ? "cursor" : $"{s.IsBuiltin} {s.animal} {s.pattern == Pattern.solid} {s.accessory == Accessory.none}";
        if (need != form) { form = need; side.Children.Clear(); updates.Clear(); if (tab == 0) StyleForm(s); else CursorForm(); }
        filling = true; foreach (var u in updates) u(s); filling = false;
    }
    void Head(string t) => side.Children.Add(new TextBlock { Text = t, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 10, 0, 6) });
    void Note(string t) => side.Children.Add(new TextBlock { Text = t, FontSize = 12, Foreground = Soft, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6), LineHeight = 18 });
    void Row(string t, FrameworkElement e, double label = 92)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 8), MinHeight = 24 }; var l = new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center, Width = label };
        AutomationProperties.SetName(e, t); e.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(l); d.Children.Add(e); side.Children.Add(d);
    }
    void Words(string t, Func<Style, string> get, Action<Style, string> put, int max = 40)
    {
        var b = new TextBox { MaxLength = max, Padding = new Thickness(4, 3, 4, 3) }; b.TextChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Text)); };
        updates.Add(s => { if (b.Text != get(s)) b.Text = get(s); }); Row(t, b);
    }
    void Pick(string t, string[] names, Func<Style, int> get, Action<Style, int> put)
    {
        var b = new ComboBox { ItemsSource = names, Padding = new Thickness(6, 3, 4, 3) }; b.SelectionChanged += (o, e) => { if (!filling && b.SelectedIndex >= 0) model.Edit(s => put(s, b.SelectedIndex)); };
        updates.Add(s => b.SelectedIndex = get(s)); Row(t, b);
    }
    void Slide(string t, double lo, double hi, Func<Style, double> get, Action<Style, double> put)
    {
        var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Value)); };
        updates.Add(s => { if (Math.Abs(b.Value - get(s)) > 1e-4) b.Value = get(s); }); Row(t, b);
    }
    void Tint(string t, Func<Style, string> get, Action<Style, string> put)
    {
        var b = new Button { Width = 46, Height = 22, HorizontalAlignment = HorizontalAlignment.Right, Style = (System.Windows.Style)Look["tile"], Cursor = System.Windows.Input.Cursors.Hand };
        var chip = new Border { Height = 20, Width = 44, CornerRadius = new CornerRadius(10), BorderBrush = B("C9C9C7"), BorderThickness = new Thickness(1), Margin = new Thickness(-4, -6, -4, -6) }; b.Content = chip;
        b.Click += (o, e) => { using (var d = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = Skin.Rgb(get(model.Current)) }) if (d.ShowDialog(new Owner(this)) == System.Windows.Forms.DialogResult.OK) { string h = Skin.Hex(d.Color.R, d.Color.G, d.Color.B); model.Edit(s => put(s, h)); } };
        updates.Add(s => chip.Background = B(get(s))); Row(t, b, 170);
    }
    sealed class Owner : System.Windows.Forms.IWin32Window { readonly Window w; public Owner(Window w) { this.w = w; } public IntPtr Handle => new System.Windows.Interop.WindowInteropHelper(w).Handle; }
    CheckBox Check(string t, Func<bool> get, Action<bool> put)
    {
        var b = new CheckBox { Content = t, Margin = new Thickness(0, 0, 0, 10), VerticalContentAlignment = VerticalAlignment.Center }; b.Click += (o, e) => put(b.IsChecked == true);
        updates.Add(s => b.IsChecked = get()); side.Children.Add(b); return b;
    }

    void StyleForm(Style s)
    {
        Words("Name", x => x.name, (x, v) => x.name = v);
        if (s.IsBuiltin) Note("Change anything to start your own copy.");
        Pick("Character", Skin.AnimalLabels, x => (int)x.animal, (x, i) => { var a = (Animal)i; if (x.word == Skin.Word(x.animal)) x.word = Skin.Word(a); if (a == Animal.fox) x.fluff = 2.4f; else if (x.animal == Animal.fox) x.fluff = 1; x.animal = a; });
        if (s.animal == Animal.picture)
        {
            Words("Emoji", x => x.emoji, (x, v) => { x.emoji = Last(v); x.imageFile = null; });
            Note("Press the Windows key and the full stop key (.) for the emoji list.");
            var b = Pill("Use my own picture…", ChoosePicture); b.HorizontalAlignment = HorizontalAlignment.Left; b.Background = B("E4E4E2"); side.Children.Add(b);
        }
        else
        {
            Head("Coat"); Pick("Pattern", Skin.PatternLabels, x => Skin.PatternPick(x.pattern), (x, i) => x.pattern = Skin.PatternFromPick(i));
            Tint("Main colour", x => x.fur, (x, v) => x.fur = v);
            if (s.pattern != Pattern.solid || s.animal == Animal.bear) Tint("Second colour", x => x.fur2, (x, v) => x.fur2 = v);
            Tint("Inside of ears", x => x.inner, (x, v) => x.inner = v);
            Head("Face"); Tint("Eyes", x => x.eye, (x, v) => x.eye = v); Tint("Pupils", x => x.pupil, (x, v) => x.pupil = v);
            Slide("Eye size", 0.6, 1.4, x => x.eyeSize, (x, v) => x.eyeSize = (float)v); Slide("Pupil size", 0.3, 0.95, x => x.pupilSize, (x, v) => x.pupilSize = (float)v);
            if (s.animal == Animal.cat || s.animal == Animal.bunny || s.animal == Animal.bear) Check("Nose", () => model.Current.nose, v => model.Edit(x => x.nose = v));
            Head("Shape"); Slide("Body", 0.8, 1.35, x => x.chub, (x, v) => x.chub = (float)v); Slide("Head", 0.8, 1.25, x => x.head, (x, v) => x.head = (float)v);
            Slide("Ears", 0.5, 1.5, x => x.ears, (x, v) => x.ears = (float)v); Slide("Tail", 0.4, 1.3, x => x.tail, (x, v) => x.tail = (float)v);
            if (s.animal != Animal.bunny && s.animal != Animal.bear) Slide("Tail fluff", 0.8, 3, x => x.fluff, (x, v) => x.fluff = (float)v);
            Head("Extras"); Pick("Wearing", Skin.AccessoryLabels, x => (int)x.accessory, (x, i) => x.accessory = (Accessory)i);
            if (s.accessory != Accessory.none) Tint("Its colour", x => x.accessoryColor, (x, v) => x.accessoryColor = v);
        }
        Head("Sticker"); Tint("Edge colour", x => x.outline, (x, v) => x.outline = v); Slide("Edge width", 0, 2, x => x.outlineWidth, (x, v) => x.outlineWidth = (float)v);
        Words("Says", x => x.word, (x, v) => x.word = v, 10); Tint("Hearts and stars", x => x.accent, (x, v) => x.accent = v);
    }
    static string Last(string v) { var e = System.Globalization.StringInfo.GetTextElementEnumerator(v); string l = ""; while (e.MoveNext()) { var t = e.GetTextElement(); l = l.EndsWith("\u200D") || t == "\uFE0F" || t == "\u200D" || t.StartsWith("\u200D") ? l + t : t; } return l; }
    void ChoosePicture()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Pick a picture. A PNG with a transparent background looks best.", Filter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff" };
        if (d.ShowDialog(this) != true) return;
        try { using (System.Drawing.Image.FromFile(d.FileName)) { } model.UsePicture(d.FileName); }
        catch (Exception e) when (e is OutOfMemoryException || e is System.IO.IOException || e is UnauthorizedAccessException) { System.Windows.MessageBox.Show(this, "That picture can't be opened. Try a PNG or JPEG.", "Cat Cursor"); }
    }

    void CursorForm()
    {
        var c = model.set; Slider vol = null; CheckBox dot = null;
        Slider Level(string t, double lo, double hi, Func<double> get, Action<double> put) { var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (!filling) { put(b.Value); model.SaveSoon(); } }; updates.Add(s => b.Value = get()); Row(t, b, 66); return b; }
        void Line() => side.Children.Add(new Border { Height = 1, Background = B("DEDEDC"), Margin = new Thickness(0, 4, 0, 12) });
        Level("Size", 36, 150, () => c.size, v => c.size = v); Level("Opacity", 0.3, 1, () => c.opacity, v => c.opacity = v); Line();
        Check("Hide the normal arrow", () => c.hidePointer, v => { c.hidePointer = v; dot.IsEnabled = v; model.SaveSoon(); });
        dot = Check("Show a dot where you click", () => c.showDot, v => { c.showDot = v; model.SaveSoon(); }); dot.IsEnabled = c.hidePointer;
        Check("Step aside while I type", () => c.hideTyping, v => { c.hideTyping = v; model.SaveSoon(); }); Check("Nap when I'm away", () => c.naps, v => { c.naps = v; model.SaveSoon(); }); Line();
        Check("Sound effects", () => c.sounds, v => { c.sounds = v; vol.IsEnabled = v; model.SaveSoon(); model.Sound(Act.meow); });
        vol = Level("Volume", 0.05, 1, () => c.soundVolume, v => { c.soundVolume = v; model.Sound(Act.meow); }); vol.IsEnabled = c.sounds; Line();
        Check("Open when I sign in", () => model.AtLogin, v => { try { model.AtLogin = v; } catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException) { System.Windows.MessageBox.Show(this, "Windows didn't allow that: " + e.Message, "Cat Cursor"); } Fill(); }); Line();
        Head("What it reacts to");
        Note("Click: taps with a paw\nDrag: pulls with both paws\nScroll: rolls up\nVolume keys: talks\nGentle shake: purrs\nHard shake: gets dizzy\nAn app opening: waits with you\nLeft alone: sits, then sleeps");
        Note("Ctrl + Alt + Shift + C turns the cat on or off from anywhere.");
    }

    /// For the tests: a picture of the window's contents.
    public void Snap(string path)
    {
        var root = (FrameworkElement)Content; var r = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual();
        using (var g = v.RenderOpen()) { g.DrawRectangle(Page, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight)); g.DrawRectangle(new VisualBrush(root) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight)); }
        r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = System.IO.File.Create(path)) e.Save(f);
    }
    public IEnumerable<string> ClickEverything()     // for the tests: presses every move, tab and style
    {
        void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        foreach (var m in moves) { Press(m.Value); yield return "move " + m.Key; }
        Press(tabCursor); yield return "cursor tab"; Press(tabStyle); yield return "style tab"; Press(bone); yield return "bones on"; Press(bone); yield return "bones off";
        for (int i = 0; i < gallery.Children.Count; i++) { Press((Button)gallery.Children[i]); yield return "style " + model.Current.name; }
    }
}

/// Rows that wrap, each one centred.
sealed class Rows : System.Windows.Controls.Panel
{
    Size Place(double width, bool put)
    {
        double y = 0; var row = new List<UIElement>(); double x = 0;
        void Flush() { double h = 0, at = (width - x) / 2; foreach (var c in row) { if (put) c.Arrange(new Rect(new Point(at, y), c.DesiredSize)); at += c.DesiredSize.Width; h = Math.Max(h, c.DesiredSize.Height); } y += h; row.Clear(); x = 0; }
        foreach (UIElement c in Children) { if (x + c.DesiredSize.Width > width && row.Count > 0) Flush(); row.Add(c); x += c.DesiredSize.Width; }
        Flush(); return new Size(width, y);
    }
    protected override Size MeasureOverride(Size s) { foreach (UIElement c in Children) c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return Place(double.IsInfinity(s.Width) ? 480 : s.Width, false); }
    protected override Size ArrangeOverride(Size s) { Place(s.Width, true); return s; }
}
