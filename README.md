# Mod_Hacknet
Hacknet のMod置き場です。  

ゲームリンク  
https://store.steampowered.com/app/365450  

# 公開中のMod
## HacknetBorderless
Steam版『Hacknet』のフルスクリーン動作を**真のボーダーレスフルスクリーン（枠なし全画面ウィンドウ）**に変更する `FNA.dll` パッチャーです。  
`Hacknet.exe` 本体は一切改変せず、`FNA.dll` 変更前には自動で `FNA.dll.bak` にバックアップを作成します。

### 仕組み・修正内容
Windows版 Hacknet（FNA 17.2 + SDL2 + OpenGL）のフルスクリーン設定では、以下の要因により Alt+Tab やマルチモニター操作時に最小化・チラつき・フォーカス奪取が発生します。
* `FNA.dll` の `SDL2_FNAPlatform.RunLoop` がフォーカス喪失時に強制的にフルスクリーン解除を行う
* `SDL2` がデフォルトでフォーカス喪失時に最小化する（`SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS`）
* Windows の OpenGL ドライバが `SDL_WINDOW_FULLSCREEN_DESKTOP` やモニター解像度完全一致の枠なしウィンドウを排他フルスクリーンへ自動昇格させる

本パッチャーは `FNA.dll` に以下3点の最小限のILパッチを適用してこれらを解消します：
1. `SDL2_FNAPlatform.ProgramInit` で `SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS=0` を設定
2. `SDL2_FNAPlatform.RunLoop` でフォーカス喪失／復帰時の `SDL_SetWindowFullscreen` 切替を無効化
3. `SDL2_FNAPlatform.ApplyWindowChanges` で `SDL_WINDOW_FULLSCREEN_DESKTOP` の代わりに、枠なし通常ウィンドウ（`SDL_SetWindowBordered(FALSE)`、モニター座標に `幅 × (高さ + 1px)` で配置）を使用（ウィンドウモードに戻した際は枠も自動復元）

# 導入方法
[releases](https://github.com/yu-ituki/Mod_Hacknet/releases) に上がっている zip をダウンロードし、ゲームのインストールフォルダ直下（`Hacknet.exe` と `FNA.dll` があるフォルダ）に展開してください。

1. **`apply.bat`** を実行すると、`FNA.dll.bak` にバックアップを作成した上で `FNA.dll` にパッチを適用します。
2. パッチ適用後は、Steam から普通に Hacknet を起動するだけで動作します（ゲーム内設定はフルスクリーンONのままでOK）。

### 元に戻す方法（アンインストール）
* **`restore.bat`** を実行すると、`FNA.dll.bak` から元の `FNA.dll` を復元します。
* または Steam の「ゲームファイルの整合性を確認」でも元に戻せます。
* 不要になった `HacknetBorderlessPatcher.exe` / `apply.bat` / `restore.bat` は削除して問題ありません。

# ビルド手順
## 開発環境
* Windows 10/11
* .NET 7 SDK

## ビルド手順
1. `build.bat` を実行すると、`publish/` フォルダに単一実行ファイル版（`HacknetBorderlessPatcher.exe`）と `apply.bat` / `restore.bat` が出力されます。
2. `publish/` の中身を Hacknet のインストールフォルダへコピーし、`apply.bat` を実行してください。

# その他
その他不明点があれば[こちら](https://x.com/ituki_yu)に質問してきてください。  

# ライセンスと免責
MITライセンスです。  
あと何も責任は取りません。  
