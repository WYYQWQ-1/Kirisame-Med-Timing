# Acknowledgements / 第三方许可

本 mod（Kirisame Med Timing）在实现过程中使用/改编了下列开源项目的部分代码或设计，
在此按各自许可证致谢并保留原始许可声明。

---

## Direct Reload & Painless Meds (RZ-99) — MIT

作者 cavok / RZ-99 · https://github.com/Diao/direct-reload-painless-meds

本 mod 的批量手术逻辑、诊断消息、动画同步设置与服务端配置结构，最初源自该项目的实现。
该项目自身声明其批量手术实现改编自 SoftCoreMeds，在此一并致谢。
本 mod 对上述部分做了独立维护与改动（含 Surgery 技能直读、耐久扣除前的还原校验等）。

```
MIT License

Copyright (c) RZ-99 / cavok

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

---

## SoftCoreMeds — 致谢

RZ-99 的 Direct Reload & Painless Meds 声明其批量手术实现改编自 SoftCoreMeds；
本 mod 沿用该实现路线，一并致谢。

---

## BlackHawk's QuickMeds — MIT

本 mod 的移动限制 / 治疗自动取消相关实现（`KirisameMedTiming.Client.Qm`）改编自
BlackHawk 的 QuickMeds（版权行沿用其原始许可文件）。

```
MIT License

Copyright (c) 2026 BLACK HAWK

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
