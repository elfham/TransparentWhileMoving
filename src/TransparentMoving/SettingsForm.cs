namespace TransparentMoving;

/// <summary>不透明度の設定画面。スライダー操作中は画面自身がその不透明度になりプレビューできる。</summary>
public sealed class SettingsForm : Form
{
    private readonly TrackBar _slider;
    private readonly Label _valueLabel;
    private readonly System.Windows.Forms.Timer _previewReset = new() { Interval = 1000 };
    private readonly AppSettings _current;

    public AppSettings Result => _current with { OpacityPercent = _slider.Value };

    public SettingsForm(AppSettings current)
    {
        _current = current.Normalize();

        Text = "TransparentMoving の設定";
        Icon = AppIcon.Load(SystemInformation.SmallIconSize);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        // サイズ (スライダー幅 320 など) は 96 DPI 基準で書いている。基準を明示しないと
        // 現在の DPI が基準になり、高 DPI でも拡大されない。
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        _valueLabel = new Label { AutoSize = true, Margin = new Padding(3, 3, 3, 6) };
        _slider = new TrackBar
        {
            Minimum = AppSettings.MinOpacity,
            Maximum = AppSettings.MaxOpacity,
            TickFrequency = 10,
            SmallChange = 5,
            LargeChange = 10,
            Value = _current.OpacityPercent,
            Width = 320,
        };
        var hint = new Label
        {
            AutoSize = true,
            Text = "移動・リサイズ中のウィンドウの不透明度です。\nスライダーを動かすと、この画面で見え方を確認できます。",
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 0, 3, 12),
        };

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "キャンセル", DialogResult = DialogResult.Cancel, AutoSize = true };
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Controls = { cancel, ok },
        };
        AcceptButton = ok;
        CancelButton = cancel;

        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
        layout.Controls.Add(_valueLabel);
        layout.Controls.Add(_slider);
        layout.Controls.Add(hint);
        layout.Controls.Add(buttons);
        Controls.Add(layout);

        _slider.ValueChanged += (_, _) => { UpdateLabel(); Preview(); };
        _slider.MouseDown += (_, _) => _previewReset.Stop();
        _slider.MouseUp += (_, _) => _previewReset.Start();
        _previewReset.Tick += (_, _) => { _previewReset.Stop(); Opacity = 1.0; };
        UpdateLabel();
    }

    private void UpdateLabel() => _valueLabel.Text = $"不透明度: {_slider.Value}%";

    private void Preview()
    {
        Opacity = _slider.Value / 100.0;
        if (!_slider.Capture) { _previewReset.Stop(); _previewReset.Start(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _previewReset.Dispose();
            Icon?.Dispose(); // Form は自分の Icon を破棄しない (開くたびに読み込むため)
        }
        base.Dispose(disposing);
    }
}
