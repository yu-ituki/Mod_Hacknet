# Mod_Hacknet
Hacknet のMod置き場です。  

ゲームリンク  
https://store.steampowered.com/app/365450  

# 公開中のMod
## HacknetBorderless
Hacknet をボーダーレスフルスクリーン（枠なし全画面）で動かせるようにするModです。  
元の状態だと Alt+Tab やマルチモニターで別画面をクリックしたときに画面が最小化したりチラついたりするので、それを起きないようにします。  
（ゲーム内の設定でウィンドウモードに戻した場合は、ちゃんと普通のウィンドウ枠に戻ります）  

## HacknetTabComplete
Hacknet のターミナルで Tab 補完を Linux のように使いやすくするModです。  
候補が複数あるときに Tab を押すたびに順番に切り替えられるようになり、`rm ` などスペースだけの状態からでもフォルダ内の全ファイル・フォルダを補完できます（日本語ファイル名で詰む問題もこれで解決します）。  
`Shift + Tab` で逆順にも戻せます。  
詳細は[こちら](./TabComplete/README.md)に書いてます。  

# 導入方法
※2つのModは別々に導入・併用できます。

1. まずは [releases](https://github.com/yu-ituki/Mod_Hacknet/releases) から使いたいModの zip をダウンロードしてきてください。  
   * ボーダーレス化: `HacknetBorderless_vX.X.X.zip`
   * Tab 補完改善: `HacknetTabComplete_vX.X.X.zip`
2. 次に Hacknet のインストールフォルダを開きます。  
   Steamのライブラリで `Hacknet` を右クリック → 「管理」 → 「ローカルファイルを閲覧」で開けます。  
3. ダウンロードした zip の中身を、開いたフォルダ直下（`Hacknet.exe` や `FNA.dll` がある場所）に展開してください。  
4. 展開した **`apply.bat`** をダブルクリックして実行してください。  
   （初回実行時に元のファイルが `.bak` として自動でバックアップされます）  
   （パッチャーの exe はたまにウイルスチェッカーに引っかかるっぽいので、何かあったら気にせず除外設定してください）  
5. 「パッチ適用が完了しました」と出たら完了です。  

あとは普通に Steam から Hacknet を起動すれば動きます。  
（両方入れる場合は、1つ目の `apply.bat` を実行してから2つ目の zip を展開して `apply.bat` を実行してください）  

## 元に戻す方法
* 同じフォルダの **`restore.bat`** をダブルクリックすると、バックアップから元の状態に戻ります。  
* もしくは Steam のライブラリで `Hacknet` を右クリック → 「プロパティ」 → 「インストール済みファイル」 → 「ゲームファイルの整合性を確認」でも元に戻せます。  
* 不要になったパッチャーの exe / `apply.bat` / `restore.bat` はそのまま消してしまって大丈夫です。  

# ビルド手順
## 開発環境
* Windows 10/11
* .NET 7 SDK

## ビルド手順
1. ボーダーレス化Modはルートの `build.bat`、Tab 補完Modは `TabComplete/build.bat` を叩いてください。  
2. それぞれの `publish` フォルダに実行ファイルと `apply.bat` / `restore.bat` が出力されるので、Hacknet のインストールフォルダにコピーして `apply.bat` を実行すれば動きます。  

# その他
その他不明点があれば[こちら](https://x.com/ituki_yu)に質問してきてください。  

# ライセンスと免責
MITライセンスです。  
あと何も責任は取りません。  
