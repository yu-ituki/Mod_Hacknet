# HacknetTabComplete
Hacknet のターミナルで Tab 補完を使いやすくするModです。  

元の状態だと、日本語ファイル名の先頭が同じファイルが複数あったり、最初から日本語だけのファイル名だったりすると、Tab 補完が途中で止まって日本語も打てず詰んでしまいます。  
このModを入れると、Tab キーを押すだけで候補を順番に切り替えられるようになります。  

# できること
* 候補が複数あるとき、Tab をもう1回押すと候補を順番に切り替えられます
* `Shift + Tab` で逆順にも戻せます
* `rm ` のようにコマンド＋スペースだけの状態から Tab を押しても、そのフォルダ内の全ファイル・フォルダを順番に補完できます（先頭が日本語だけのファイルも入力できます）

# 導入方法
1. [releases](https://github.com/yu-ituki/Mod_Hacknet/releases) から `HacknetTabComplete_vX.X.X.zip` をダウンロードしてきてください。  
2. Hacknet のインストールフォルダを開きます（Steamライブラリで `Hacknet` を右クリック → 「管理」 → 「ローカルファイルを閲覧」）。  
3. zip の中身（`HacknetTabCompletePatcher.exe`、`apply.bat`、`restore.bat`）を `Hacknet.exe` と同じ場所に展開してください。  
4. **`apply.bat`** をダブルクリックして実行してください。  
   （初回実行時に元の `Hacknet.exe` が `Hacknet.exe.bak` に自動でバックアップされます）  

あとは普通に Steam から起動すれば動きます。  
ボーダーレス化Mod（`HacknetBorderless`）と併用しても問題ありません。  

# 元に戻す方法
* **`restore.bat`** をダブルクリックすると、バックアップから元の状態に戻ります。  
* もしくは Steam の「ゲームファイルの整合性を確認」でも元に戻せます。  
