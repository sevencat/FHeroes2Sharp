# FHeroes2Sharp

<p align="center">
  <img src="assets/banner.jpg" alt="FHeroes2Sharp — 用 C# / .NET 重写《魔法门之英雄无敌 II》引擎" width="896">
</p>

[![CI](https://github.com/sevencat/FHeroes2Sharp/actions/workflows/ci.yml/badge.svg)](https://github.com/sevencat/FHeroes2Sharp/actions/workflows/ci.yml)

C# / .NET 10 / SDL2 版的《魔法门之英雄无敌 II》引擎重制，移植自
[fheroes2](https://github.com/ihhub/fheroes2)（C++，GPLv2）。

* 平台：**仅 Windows x64**（Win10/11）。客户端项目固定 `win-x64` 运行时标识符，原生 SDL2 /
  SDL2_ttf 按它解析，非 Windows 或 32 位进程启动时直接报错退出（ADR-025）；
  exe 图标与窗口图标来自同一份 `assets/logo.ico`（`AssetProbe` 等工具不受此限制）。
* 

## 作者

<p align="left">
  <img src="assets/author.jpg" alt="作者 sevencat" width="160">
</p>

[sevencat](https://github.com/sevencat) 发起并维护本项目：负责 C# 侧的分层设计、与原版
fheroes2 逐字节对拍的工具链，以及每个里程碑的落地。移植参考实现为 GPLv2 的
[fheroes2](https://github.com/ihhub/fheroes2)，欢迎 issue 与 PR。

## 许可

本项目为 GPLv2（与原版 fheroes2 一致），**不包含**任何原版游戏资源；
运行需要玩家自备正版《英雄无敌 II》。原版位图字体、`.agg`、`.h2d` 等资源永远不会进入仓库。
