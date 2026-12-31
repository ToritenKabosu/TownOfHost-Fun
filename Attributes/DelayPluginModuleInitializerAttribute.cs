namespace TownOfHost.Attributes;

/// <summary>
/// <see cref="Main.Load"/>で起動時に初期化するメソッドに使う<br/>
/// staticメソッドの前に [DelayPluginModuleInitializer] と付けると起動画面のスプラッシュスクリーン表示時に自動で呼び出される<br/>
/// [DelayPluginModuleInitializer(InitializePriority.High)] のようにすることで呼び出される順番を指定できる
/// </summary>
public sealed class DelayPluginModuleInitializerAttribute : InitializerAttribute<DelayPluginModuleInitializerAttribute>
{
    public DelayPluginModuleInitializerAttribute() : base() { }
    public DelayPluginModuleInitializerAttribute(InitializePriority priority) : base(priority)
    {
    }
}