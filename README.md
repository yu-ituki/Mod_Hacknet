# Mod_Hacknet
Hacknet のMod置き場です。  

ゲームリンク  
https://store.steampowered.com/app/365450  

# 公開中のMod
## HacknetBorderless
Hacknet をボーダーレスフルスクリーン（枠なし全画面）で動かせるようにするModです。  
元の状態だと Alt+Tab やマルチモニターで別画面をクリックしたときに画面が最小化したりチラついたりするので、それを起きないようにします。  
（ゲーム内の設定でウィンドウモードに戻した場合は、ちゃんと普通のウィンドウ枠に戻ります）  

# 導入方法
1. まずは [releases](https://github.com/yu-ituki/Mod_Hacknet/releases) から最新の `HacknetBorderless_vX.X.X.zip` をダウンロードしてきてください。  
2. 次に Hacknet のインストールフォルダを開きます。  
   Steamのライブラリで `Hacknet` を右クリック → 「管理」 → 「ローカルファイルを閲覧」で開けます。  
3. ダウンロードした zip の中身（`HacknetBorderlessPatcher.exe`、`apply.bat`、`restore.bat`）を、開いたフォルダ直下（`Hacknet.exe` や `FNA.dll` がある場所）に展開してください。  
4. 展開した **`apply.bat`** をダブルクリックして実行してください。  
   （初回実行時に元の `FNA.dll` が自動で `FNA.dll.bak` にバックアップされます）  
   （`HacknetBorderlessPatcher.exe` はたまにウイルスチェッカーに引っかかるっぽいので、何かあったら気にせず除外設定してください）  
5. 「パッチ適用が完了しました」と出たら完了です。  

あとは普通に Steam から Hacknet を起動すれば動きます。  
ゲーム内の設定はフルスクリーンのままで大丈夫です。  

## 元に戻す方法
* 同じフォルダの **`restore.bat`** をダブルクリックすると、バックアップから元の状態に戻ります。  
* もしくは Steam のライブラリで `Hacknet` を右クリック → 「プロパティ」 → 「インストール済みファイル」 → 「ゲームファイルの整合性を確認」でも元に戻せます。  
* 不要になった `HacknetBorderlessPatcher.exe` / `apply.bat` / `restore.bat` はそのまま消してしまって大丈夫です。  

# ビルド手順
## 開発環境
* Windows 10/11
* .NET 7 SDK

## ビルド手順
1. `build.bat` を叩いてください。  
2. `publish` フォルダに `HacknetBorderlessPatcher.exe`、`apply.bat`、`restore.bat` が出力されるので、Hacknet のインストールフォルダにコピーして `apply.bat` を実行すれば動きます。  

# その他
その他不明点があれば[こちら](https://x.com/ituki_yu)に質問してきてください。  

# ライセンスと免責
MITライセンスです。  
あと何も責任は取りません。  
