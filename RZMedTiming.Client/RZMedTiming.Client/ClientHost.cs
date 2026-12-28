using System;

namespace KirisameMedTiming.Client
{
    /// <summary>
    /// SPT 5.0 (IL2CPP / BepInEx 6) 下 BasePlugin 不是 MonoBehaviour。
    /// 这个轻量宿主组件只负责把 Update / OnGUI 转发给插件。
    /// </summary>
    public sealed class ClientHost : UnityEngine.MonoBehaviour
    {
        public ClientHost(IntPtr pointer) : base(pointer)
        {
        }

        private void Update()
        {
            Plugin.Tick();
        }

        private void OnGUI()
        {
            Plugin.OnGui();
        }
    }
}
