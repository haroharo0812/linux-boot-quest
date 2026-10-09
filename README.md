# ブートクエスト Linux 編 ～電源ボタンからアプリまで～

**PC が物理的に起動して Linux カーネルが制御を握るまで**、**物理デバイスと OS (sysfs・udev・ドライバー) の関係**、そして **systemd・ミドルウェア (PostgreSQL・nginx・php-fpm・Zabbix・Redmine) とアプリの動き** までを、低解像度 (384×216) のドット絵アニメーションで解説するゲーム風アプリケーションです。
[ブートクエスト Windows 編](../windows-boot-quest) の姉妹版で、[リナックスクエスト](../linux-kernel-quest) と同じ作りです。

物理 PC の起動 (UEFI → shim → GRUB → カーネル → initramfs → switch_root → systemd) は一次情報の調査にもとづいて説明し、**この PC の WSL で実際に動いている VM とディストリ** を「実機ラボ」で読んで、物理 PC との違いを実物で見せます。
作る前に集めた情報と出典は [docs/調査メモ.md](docs/調査メモ.md) にまとめています。

![タイトル](docs/screenshots/00_title.png)

## できること

| 画面 | 内容 |
| --- | --- |
| ぼうけん (10 ステージ・58 場面) | 電源と UEFI → ブートローダー → カーネルの目覚め → initramfs と PID 1 → デバイスの木 sysfs → udev とドライバー → I/O の旅 → systemd とターゲット → ミドルウェアの町 → アプリと網。各ステージの最後にクイズ 3 問、用語ずかん 48 語 |
| 実機ラボ (WSL) | インストール済みの WSL ディストリを選び、読むだけの診断スクリプトと 5 つの実験を root で流す。概要・起動・機器・ドライバ・systemd・ミドル・実験・比較の 8 タブ |

台詞と絵には実機ラボの値がそのまま入ります (例:「VMBus を 1.61 秒、SCSI を 2.40 秒の時点で見つけていた」「新しいバックエンドは PID 3696、親は postmaster (PID 48)」)。
WSL が無い PC では、作者の PC で取った控え (Ubuntu 26.04・AlmaLinux 9・Oracle Linux 9.1 ×2) で同じ画面を見られます。

### ステージ

| # | ステージ | 物理 PC の話 (調査) | この PC の WSL で実測したこと |
| --- | --- | --- | --- |
| 1 | 電源と UEFI | PWR_OK・リセットベクタ・SEC/PEI/DXE/BDS・ESP | EFI なし・DMI なし・ACPI 表 6 枚 (Hyper-V 製)・メモリ地図 5 区画 |
| 2 | ブートローダー | shim (Microsoft 署名) → GRUB → カーネル・EFI stub・UKI・UEFI CA 2011 の期限 | カーネルコマンドライン (initrd=\initrd.img WSL_ROOT_INIT=1 …) |
| 3 | カーネルの目覚め | start_kernel・/init | dmesg: Hyper-V 検出・VMBus 1.61 秒・SCSI 2.40 秒・初期化の終わり 2.51 秒 |
| 4 | initramfs と PID 1 | dracut / initramfs-tools・switch_root | WSL の init → 各ディストリの systemd、PID 名前空間は別・ネットワークは共通、VHDX が SCSI の LUN (sda〜sdg) |
| 5 | デバイスの木 sysfs | NVMe → PCIe ルートポート → ホストブリッジ → ACPI | ルートのディスク sde → sd → hv_storvsc → VMBus (MSFT1000) → ACPI、VMBus 機器 85 個、PCI 3 個 (virtio-fs・virtio コンソール・dxgkrnl) |
| 6 | udev とドライバー | modalias・uevent・coldplug | Hyper-V のドライバーは組み込み (lsmod は 13 個)、udev が動くのは Ubuntu だけ、/dev は devtmpfs |
| 7 | I/O の旅 | read() → VFS → ext4 → blk-mq → ドライバー | I/O スケジューラ none、32MB の直接読みで読み取り +48 回・99ms・HYP 割り込み +49 |
| 8 | systemd とターゲット | sysinit → basic → multi-user → graphical、After/Requires/Wants | AlmaLinux 9: critical-chain (postgresql +0.41 秒 → zabbix-server) とジャーナルの順番 |
| 9 | ミドルウェアの町 | postmaster と補助プロセス・nginx の master/worker・php-fpm のプール | 接続ごとの fork を実験で確認、PostgreSQL 18 の io worker、Zabbix 52 プロセス・DB 接続 23 本 |
| 10 | アプリと網 | listen・FastCGI・リクエストの旅 | 別ディストリの nginx に 80 番でつながるが持ち主は見えない (ネットワーク共通・PID 別) |

### 実機ラボの実験

| 実験 | 確かめること | 作者の PC での結果 |
| --- | --- | --- |
| 1 PostgreSQL の接続 | psql で 1 本つなぎ、postmaster の子にバックエンドが増えるか | AlmaLinux 9: バックエンド PID 3696 の親が postmaster (PID 48) |
| 2 ディスクを読む | ルートのディスクを 32MB 直接読み (dd iflag=direct → /dev/null)、/sys/block/X/stat と /proc/interrupts の差 | Ubuntu: 読み取り +48 回・99ms・HYP +49 |
| 3 udev とドライバー | udevadm info の属性と、VMBus 機器の modalias を modprobe -R で引けるか | ID_BUS=scsi・ID_MODEL=Virtual_Disk、7 種のドライバーを引けた |
| 4 Web | localhost:80・3000・8080 に HTTP でつなぎ、窓口のプロセスが見えるか | Oracle Linux から nginx/1.20.1 が応答・持ち主は見えない |
| 5 起動の順番 | journalctl -b から systemd が起こした順番と時刻 | AlmaLinux 9: basic 8.88 → nginx 9.03 → postgresql 9.33 → multi-user 9.50 秒 |

- 診断と実験は **ファイルや設定を書き換えません** (読むだけ。実験 1 は psql で 1 本つなぐだけ、実験 4 は HTTP の GET なので相手のアクセスログには 1 行残ります)。見える範囲を広げるため root (`wsl -u root`) で流します。
- **止まっているディストリを調べると、そのディストリが起動します** (その分 VM に SCSI のディスクが 1 台増えます)。
- 結果は `%APPDATA%\LinuxBootQuest\lab.json` に残ります。初回はこの PC の結果が無いので控えを表示し、診断した時点でこの PC の結果に切り替わります (控えの結果は混ぜません)。
- Docker Desktop の内部用ディストリは対象外です。

## 操作

| キー | 内容 |
| --- | --- |
| Enter / Space / クリック | すすむ・決定 (ラボでは選んだディストリを診断) |
| ← / Backspace / 右クリック | 1 コマもどる (ラボではタブ切替) |
| ↑ ↓ / PgUp PgDn | 選ぶ・スクロール |
| A | 自動再生 (ラボでは全ディストリを診断) |
| 1〜5 | ラボの「実験」タブで実験を実行 |
| L | 実機ラボ (タイトルで) |
| M / + - / F11 / F12 / F1 | 音 / 文字の速さ / 全画面 / 画面を保存 / 操作説明 |
| Esc | もどる |

起動はデスクトップの「ブートクエスト Linux 編」、または `起動.cmd`。

## 構成

```
linux-boot-quest
├ src
│ ├ LinuxBootQuest.Core   UI に依存しない部分
│ │ ├ Lab                 wsl.exe の実行・診断スクリプトと 5 つの実験・結果の読み取り (dmesg・memmap・sysfs・systemd・ss・ps)
│ │ ├ Knowledge           UEFI の段階・shim/GRUB の鎖・systemd のターゲット・VMBus のドライバー・virtio の種類・ACPI 表 (出典つき)
│ │ ├ Content             10 ステージの台本と、台詞に実測値を差し込む LabFacts
│ │ └ Data                作者の PC の WSL で取った控え (lab-snapshot.json)
│ └ LinuxBootQuest.App    WinForms。384×216 のキャンバスを整数倍に拡大
├ tests/LinuxBootQuest.Tests  外部パッケージなしのテストランナー (48 件)
├ docs                        調査メモ・全 72 画面のスクリーンショット
└ 起動.cmd
```

- .NET 10 (net10.0-windows)、外部 NuGet パッケージなし。
- 控えの作り直し: `dotnet run --project tests\LinuxBootQuest.Tests -- --capture .` (この PC の WSL を全部調べ、実験も全部流す)
- 台詞の確認: `dotnet run --project tests\LinuxBootQuest.Tests -- --facts` (控えから作った差し込み値と全台詞を表示)
- 全画面の書き出し: `dist\LinuxBootQuest.exe --shots <フォルダ>`

## テスト

```
dotnet run --project tests\LinuxBootQuest.Tests
```

48 件。台本 (全台詞が会話窓 3 行に収まる・差し込みが必ず解決される・控えでは「未取得」が出ない)、診断結果の読み取り (dmesg・メモリ地図・sysfs の道・VMBus・PCI・割り込み・critical-chain・blame・ユニット・ss・ps)、実験の読み解き、控えの実測が理屈どおりか (ネットワーク名前空間は共通・PID 名前空間は別・hv_storvsc は組み込みで lsmod に出ない・バックエンドの親は postmaster)、スクリプトに書き換えの命令が無いこと、全 58 場面を 6 つの時刻で描いて会話窓にはみ出さないこと (控えでも空のデータでも)、画面遷移、自動撮影の枚数、そして **この PC の WSL で診断とディスクの読み取り実験を本当に流す結合テスト** (WSL が無ければ省略) です。

## スクリーンショット

| | |
| --- | --- |
| ![WSL と物理 PC](docs/screenshots/s01_04_l1_wsl.png) | ![信頼の鎖](docs/screenshots/s02_02_l2_chain.png) |
| ![dmesg](docs/screenshots/s03_04_l3_buses.png) | ![名前空間](docs/screenshots/s04_04_l4_ns.png) |
| ![sysfs の道](docs/screenshots/s05_04_l5_chain.png) | ![udev](docs/screenshots/s06_05_l6_props.png) |
| ![ディスクを読む](docs/screenshots/s07_04_l7_dd.png) | ![critical-chain](docs/screenshots/s08_04_l8_chain.png) |
| ![PostgreSQL](docs/screenshots/s09_01_l9_postmaster.png) | ![共通のネットワーク](docs/screenshots/s10_02_l10_shared.png) |
| ![ラボ 比較](docs/screenshots/95_lab_7_比較.png) | ![ラボ 機器](docs/screenshots/95_lab_2_機器.png) |
