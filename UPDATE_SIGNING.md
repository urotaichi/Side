# アップデート署名の設定

Side の自動更新は、`side.xml` と配布ファイルを署名で検証します。公開鍵が未設定のビルドは更新を拒否します（署名なしで続行するフォールバックはありません）。

## 初回設定

1. このリポジトリには公開鍵が設定済みです。対応する秘密鍵は、この開発環境の `%LOCALAPPDATA%\SideUpdateSigning\update-signing-private.pem` にあります。GitHub Actions Secret `UPDATE_SIGNING_PRIVATE_KEY` に秘密鍵の内容を登録してください。秘密鍵をリポジトリへ追加したり、通常のリリース成果物に含めたりしないでください。

   鍵をローテーションする場合に限り、リポジトリ外の安全な場所で `tools\New-UpdateSigningKey.ps1` を実行し、新しい公開鍵を `side\UpdateSigningPublicKey.pem` に設定して新しいクライアント版を配布してください。既存のクライアントは古い公開鍵を保持しているため、ローテーションには移行計画が必要です。

2. 更新定義XMLには、既存項目に加えて次の項目を含めます。サイズはバイト数、SHA-256はファイル全体の64桁16進数です。

   ```xml
   <UpdateSha256>...</UpdateSha256>
   <UpdateSize>...</UpdateSize>
   <InstallerSha256>...</InstallerSha256>
   <InstallerSize>...</InstallerSize>
   ```

   値はPowerShellで確認できます（例: `(Get-Item .\update.zip).Length` と `(Get-FileHash .\update.zip -Algorithm SHA256).Hash`）。`Update` と `Installer` のURLはHTTPSにしてください。署名後はXMLを変更できません。

3. 完成したXMLに署名し、生成されるバイナリ署名 `side.xml.sig` をXMLと同じ場所で公開します。公開鍵を渡して、秘密鍵との組み合わせも検証します。

   ```powershell
   .\tools\Sign-UpdateManifest.ps1 `
     -ManifestPath .\release\side.xml `
     -PrivateKeyPath "$env:LOCALAPPDATA\SideUpdateSigning\update-signing-private.pem" `
     -PublicKeyPath .\side\UpdateSigningPublicKey.pem
   ```

4. 公開鍵を含むアプリを配布し、そのサーバーに署名済み `side.xml`、`side.xml.sig`、ハッシュが一致する配布ファイルを配置します。

## 署名方式

署名対象は `side.xml` の完成したバイト列そのものです。署名はRSA-PSS / SHA-256です。XML定義の署名を検証した後にのみXMLを解析し、定義に記載されたサイズとSHA-256を各配布ファイルに照合してから展開・実行します。ファイルの改行や文字コードを含め、署名後のXMLを編集すると検証に失敗します。

既存の未署名サーバー定義は新しいクライアントで拒否されます。署名検証に対応する最初のクライアントへの移行は、既存の配布経路の限界を踏まえ、署名済みインストーラーの手動配布などで行ってください。

## GitHub Actions

Actions Secrets に `UPDATE_SIGNING_PRIVATE_KEY`（対応するPKCS#8秘密鍵PEM全文）を登録します。公開鍵は `side/UpdateSigningPublicKey.pem` としてアプリに含まれ、秘密鍵は署名ステップの実行中だけrunnerの一時ディレクトリに置かれます。既存のFTP用Secretsも引き続き必要です。workflowは署名工程で鍵ペアを照合し、Secretが未設定または鍵が不一致なら公開処理を失敗させます。

Sideリリースworkflowは公開リポジトリ `urotaichi/SuInstall` の `main` ブランチをcheckoutしてWindows x86の自己完結型exeをビルドします。SuInstallの変更をSideのリリースへ反映したい場合は、まずSuInstallリポジトリの `main` にマージしてください。
