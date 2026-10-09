namespace LinuxBootQuest.Core.Content;

/// <summary>
/// 全 10 ステージの台本 (Linux 編)。Scene はアニメーションの種類 (App 側の StageArt が描く)。
/// 台詞は 1 コマ 3 行 (全角 29 文字 × 3 行) に収まる長さ。
/// 物理 PC の話は一次情報 (UEFI・shim・GRUB・カーネル文書・man ページ) にもとづき、
/// WSL の話はこの PC の WSL で実際に読んだ値 ({key}) にもとづく。確かめきれなかったことは「とされる」と書く。
/// </summary>
public static class StageCatalog
{
    public const string Pico = "ピコ";

    public static IReadOnlyList<Stage> All { get; } = Build();

    public static Stage Get(int no) => All.First(s => s.No == no);

    private static List<Stage> Build() =>
    [
        new Stage
        {
            No = 1, Title = "電源と UEFI", MapName = "電気の泉", Phase = Phase.Hardware,
            Goal = "物理 PC と WSL の、カーネルより前を比べる",
            Beats =
            [
                new("l1_power", Pico, "ようこそ。今度は Linux の番だ。電源ボタン → PWR_OK → リセット解除までは Windows 編と同じ。CPU は 0xFFFFFFF0 から UEFI を動かし始める。"),
                new("l1_uefi", "UEFI", "私は SEC・PEI・DXE と進んでメモリと機器を使えるようにし、BDS で BootOrder を見て起動先を選ぶ。OS には ACPI 表とメモリ地図を渡す。"),
                new("l1_esp", "UEFI", "Linux の起動先は ESP の \\EFI\\<ディストリ>\\shimx64.efi が多い。Secure Boot が有効なら、私は署名を確かめてから動かす。"),
                new("l1_wsl", Pico, "でも WSL2 は違う。Windows の Hyper-V が軽量 VM を作り、カーネルを直接読み込む。この VM には EFI が{efi}。DMI の情報も{dmi}。"),
                new("l1_acpi", Pico, "それでも ACPI 表はある。この VM の表は {acpi} の {acpi.count} 枚。作ったのはパソコンの会社ではなく Hyper-V だ。"),
                new("l1_memmap", "カーネル", "VM のファームウェアが渡したメモリ地図は {memmap.count} 区画。使ってよい RAM は{memmap.ram}。0xE0000 の予約や ACPI 表の場所も書いてある。"),
            ],
            Quiz =
            [
                new("物理 PC の UEFI が OS に渡すものは？", ["ACPI 表とメモリ地図", "ディストリの名前", "root のパスワード"], 0,
                    "機器の構成 (ACPI) と、使ってよいメモリの範囲を渡す。"),
                new("WSL2 のカーネルを読み込むのは？", ["Hyper-V (Windows 側)", "GRUB", "VM の中の UEFI"], 0,
                    "この VM には /sys/firmware/efi が無かった。GRUB も通らない。"),
                new("この VM の ACPI 表を作ったのは？", ["Hyper-V", "マザーボードの会社", "ディストリ"], 0,
                    "表の作り手欄は VRTUAL / MICROSFT だった。"),
            ],
            Terms =
            [
                new("UEFI", "今の PC のファームウェア。機器を初期化し、起動先を選び、OS に情報を渡す。", 1),
                new("ESP", "EFI システムパーティション。FAT32 で、ブートローダーを置く。", 1),
                new("ACPI 表", "機器の構成や電源の情報を OS に伝える表。DSDT・FACP・APIC など。", 1),
                new("e820 / メモリ地図", "ファームウェアが渡す『使ってよいメモリ・予約されたメモリ』の一覧。", 1),
                new("WSL2", "Windows の Hyper-V の軽量 VM で、本物の Linux カーネルを動かす仕組み。", 1),
            ],
        },
        new Stage
        {
            No = 2, Title = "ブートローダー", MapName = "ローダーの橋", Phase = Phase.Loader,
            Goal = "shim → GRUB → カーネルと initramfs の受け渡しを知る",
            Beats =
            [
                new("l2_shim", "GRUB", "UEFI の db に入っているのは Microsoft の鍵。だから多くのディストリは、Microsoft に署名してもらった shim を先に動かす。"),
                new("l2_chain", "GRUB", "shim はディストリの鍵を持っていて、私 GRUB を確かめる。私はカーネルを確かめる。こうして信頼の鎖がつながる。"),
                new("l2_grub", "GRUB", "私は grub.cfg のメニューを出し、カーネル (vmlinuz) と initramfs をメモリに読み、コマンドラインを付けてカーネルに渡す。"),
                new("l2_stub", Pico, "GRUB を使わない道もある。カーネル自身が UEFI のプログラムになる EFI stub や、systemd-boot、全部を 1 つにまとめた UKI だ。"),
                new("l2_cert", Pico, "shim を署名した Microsoft UEFI CA 2011 は 2026-06-27 に期限を迎えた。新しい 2023 年の CA で署名した shim への入れ替えが進んでいる。"),
                new("l2_cmdline", Pico, "WSL ではローダーの代わりに Windows がコマンドラインを渡す。この VM では {cmdline.short}… と、CPU {nrcpus} 個の指定も入っていた。"),
            ],
            Quiz =
            [
                new("多くのディストリが UEFI の次に動かすのは？", ["shim", "systemd", "udev"], 0,
                    "Microsoft が署名した shim が、ディストリの鍵で GRUB を確かめる。"),
                new("GRUB がカーネルに渡すものは？", ["initramfs とコマンドライン", "ACPI 表", "ユーザーの一覧"], 0,
                    "カーネルと initramfs を読み、コマンドラインを付けて渡す。"),
                new("カーネル・initramfs・コマンドラインを 1 つにまとめたものは？", ["UKI", "ESP", "BCD"], 0,
                    "Unified Kernel Image。署名もまとめてできる。"),
            ],
            Terms =
            [
                new("shim", "Microsoft が署名した小さなローダー。ディストリの鍵で GRUB やカーネルを確かめる。", 2),
                new("GRUB", "Linux で広く使われるブートローダー。メニューを出し、カーネルを読み込む。", 2),
                new("vmlinuz", "圧縮されたカーネルのファイル。", 2),
                new("カーネルコマンドライン", "起動時にカーネルへ渡す設定の文字列。/proc/cmdline で読める。", 2),
                new("EFI stub / UKI", "カーネルを UEFI から直接起動する仕組みと、カーネル一式を 1 つにまとめたファイル。", 2),
            ],
        },
        new Stage
        {
            No = 3, Title = "カーネルの目覚め", MapName = "目覚めの塔", Phase = Phase.Kernel,
            Goal = "dmesg の記録で、カーネルが起きる順番を見る",
            Beats =
            [
                new("l3_start", "カーネル", "私は圧縮された自分を展開し、start_kernel から初期化を始める。この VM では {t.version} 秒の時点で『Linux version {kernel}』と名乗った。"),
                new("l3_hyperv", "カーネル", "すぐに『Hypervisor detected: Microsoft Hyper-V』と気づく。ホストの版は {hostbuild}。タイマーや割り込みを Hyper-V 向けに切り替える。"),
                new("l3_acpi", "カーネル", "次に ACPI 表を読み、CPU やメモリの配置を知る。CPU は {cpus} 個、メモリは {mem}。DMI (SMBIOS) の情報は{dmi}。"),
                new("l3_buses", "カーネル", "バスを調べて機器を見つける。この VM では VMBus を {t.vmbus} 秒、SCSI を {t.scsi} 秒の時点で見つけていた。"),
                new("l3_timeline", Pico, "dmesg はカーネルの日記だ。時刻は起動からの秒。この VM の日記には {dmesg.count} 行あった。最初の数秒で、機器の大半がそろう。"),
                new("l3_init", "カーネル", "最後に私は initramfs の /init を PID 1 として動かす。ここから先は、ユーザー空間の番だ。"),
            ],
            Quiz =
            [
                new("カーネルの起動の記録を読むコマンドは？", ["dmesg", "ls", "grub-install"], 0,
                    "カーネルのリングバッファ。時刻は起動からの秒。"),
                new("WSL のカーネルが最初の方で気づくことは？", ["Hyper-V の上で動いている", "電源が切れた", "GRUB がある"], 0,
                    "『Hypervisor detected: Microsoft Hyper-V』と記録されていた。"),
                new("カーネルが最後に動かす最初のプロセスは？", ["/init (PID 1)", "bash", "sshd"], 0,
                    "initramfs の /init が PID 1。物理 PC ならのちに systemd になる。"),
            ],
            Terms =
            [
                new("dmesg", "カーネルのリングバッファ (起動からの記録) を読むコマンド。", 3),
                new("start_kernel", "展開が終わったカーネルが最初に呼ぶ初期化の関数。", 3),
                new("PID 1", "最初のユーザー空間のプロセス。ほかのすべてのプロセスの祖先。", 3),
                new("ハイパーバイザー", "VM を動かす土台。WSL2 では Windows の Hyper-V。", 3),
            ],
        },
        new Stage
        {
            No = 4, Title = "initramfs と PID 1", MapName = "根っこの洞窟", Phase = Phase.Kernel,
            Goal = "本物のルートに乗り換えるまでと、WSL の初期化の違いを知る",
            Beats =
            [
                new("l4_initramfs", Pico, "物理 PC の initramfs は小さな仮のルート。ディスクのドライバーを読み込み、本物のルートを探してマウントする。作るのは dracut や initramfs-tools。"),
                new("l4_switch", Pico, "見つけたら switch_root で本物のルートに乗り換え、/sbin/init (多くは systemd) を PID 1 として動かし直す。仮のルートは消える。"),
                new("l4_wslinit", Pico, "WSL では initrd の中の WSL 専用の init が VM の PID 1 だ。ディストリは名前空間の中で起動され、この VM では起動から {distro.start} 秒後に {distro} の systemd が生まれた。"),
                new("l4_ns", Pico, "{distros} つのディストリは PID 名前空間が{pidns}。でもネットワーク名前空間は{netns}。だから、どのディストリにも PID 1 がいる。"),
                new("l4_disk", "カーネル", "ディストリのディスク (VHDX) は、起動のたびに SCSI のディスクとしてつながる。この VM では {disks}。{distro} のルートは {rootdev}。"),
                new("l4_nosd", Pico, "systemd を有効にしていない {nosd.distro} では、PID 1 は {nosd.pid1}。ディストリの中身が同じでも、設定で PID 1 が変わる。"),
            ],
            Quiz =
            [
                new("仮のルートから本物のルートに乗り換えるのは？", ["switch_root", "chroot -h", "mount -a"], 0,
                    "initramfs から本物のルートへ移り、init を動かし直す。"),
                new("WSL の VM の PID 1 は？", ["WSL 専用の init", "GRUB", "Windows の explorer"], 0,
                    "ディストリの systemd は、その名前空間の中の PID 1。"),
                new("この VM の複数のディストリで共通だったのは？", ["ネットワーク名前空間", "PID 名前空間", "ルートのディスク"], 0,
                    "PID は別々、ネットワークは共通だった。"),
            ],
            Terms =
            [
                new("initramfs", "起動の最初に使う小さな仮のルート。ドライバーを読み、本物のルートを探す。", 4),
                new("dracut", "initramfs を作る道具。RHEL 系・Fedora・openSUSE、Ubuntu も 25.10 から。", 4),
                new("switch_root", "initramfs から本物のルートに乗り換えて init を動かす仕組み。", 4),
                new("名前空間", "プロセスごとに見える世界 (PID・ネットワーク・マウント…) を分ける仕組み。", 4),
                new("VHDX", "WSL のディストリのディスクの入れ物。VM には SCSI のディスクとして見える。", 4),
            ],
        },
        new Stage
        {
            No = 5, Title = "デバイスの木 sysfs", MapName = "デバイスの大樹", Phase = Phase.Kernel,
            Goal = "/sys に映る機器のつながりを、実物で確かめる",
            Beats =
            [
                new("l5_sysfs", "カーネル", "私は見つけた機器を /sys/devices に木として並べ、/sys/bus にはバスごとの入口を作る。この VM で機器のあるバスは {buses.count} 種類。"),
                new("l5_vmbus", "カーネル", "WSL の主役は VMBus。Hyper-V が用意した機器が {vmbus.count} 個並び、いちばん多いのは {vmbus.top}。Windows とつながる通り道だ。"),
                new("l5_pci", "カーネル", "PCI の機器は {pci.count} 個。{pci.list}。どれも本物の基板ではなく、Hyper-V が VMBus 越しに見せている。"),
                new("l5_chain", Pico, "ルートのディスクから根までたどると {chain}。ディスク → SCSI → VMBus → ACPI の順だ。"),
                new("l5_physical", Pico, "物理 PC なら、NVMe の SSD → PCI Express のルートポート → PCI のホストブリッジ → ACPI という道になる。木の形は同じだ。"),
                new("l5_irq", "カーネル", "機器は割り込みで私を呼ぶ。この VM で多いのは {irq.top}。VMBus の知らせは『Hypervisor callback』({irq.hyp} 回) でまとめて届く。"),
            ],
            Quiz =
            [
                new("機器のつながりを木として映す場所は？", ["/sys/devices", "/etc/devices", "/home"], 0,
                    "sysfs。/sys/bus にはバスごとの入口がある。"),
                new("WSL の VM で、ディスクやネットワークがつながるバスは？", ["VMBus", "USB", "I2C"], 0,
                    "hv_storvsc・hv_netvsc などのドライバーが VMBus の機器を受け持つ。"),
                new("VMBus の機器の知らせはどう届く？", ["ハイパーバイザーのコールバック割り込み", "電子メール", "ファイルに書かれる"], 0,
                    "/proc/interrupts の HYP の行が増える。"),
            ],
            Terms =
            [
                new("sysfs", "/sys。カーネルの中の機器やドライバーの木をファイルとして見せる。", 5),
                new("VMBus", "Hyper-V と VM の間の通り道。仮想のディスクやネットワークがつながる。", 5),
                new("hv_storvsc", "VMBus 越しの仮想 SCSI のドライバー。WSL のディスクはこれ。", 5),
                new("virtio", "VM 向けの共通の機器の規格。WSL では virtio-fs やコンソールに使う。", 5),
                new("/proc/interrupts", "割り込みの回数を CPU ごとに数えた表。", 5),
            ],
        },
        new Stage
        {
            No = 6, Title = "udev とドライバー", MapName = "名札の村", Phase = Phase.Kernel,
            Goal = "機器とドライバーの結び付きと、/dev ができるまでを知る",
            Beats =
            [
                new("l6_modalias", "udev", "機器は modalias という名札を持つ。ディスクの係は {storvsc.alias}。この名札と合うドライバーをカーネルが結び付ける。"),
                new("l6_builtin", "カーネル", "ドライバーは私に組み込むか、あとからモジュールで読む。WSL のカーネルは Hyper-V のドライバーを組み込みで持ち、lsmod には {modules.count} 個しか出ない。"),
                new("l6_uevent", "udev", "機器が増えるとカーネルは uevent を出す。私 udev はそれを受けて規則を当て、/dev に入口を作り、名前や属性を付ける。"),
                new("l6_coldplug", "udev", "起動の前から居た機器は、coldplug でイベントを出し直してもらう。{udev.distro} では {coldplug} 秒の時点で終わっていた。"),
                new("l6_props", "udev", "{udev.distro} の私はルートのディスクをこう見ていた: {udev.props}。この情報が /dev/disk/by-* の名前になる。"),
                new("l6_noudev", Pico, "ところが {noudev.distro} では udev が動いていなかった。/dev は {devfs} で、カーネル自身が機器の入口を作るから、udev が無くても起動できる。"),
            ],
            Quiz =
            [
                new("機器とドライバーを結び付ける名札は？", ["modalias", "hostname", "UUID だけ"], 0,
                    "vmbus:… や pci:v…d… の形。modules.alias で引ける。"),
                new("機器が増えたときカーネルが出す知らせは？", ["uevent", "SIGKILL", "cron"], 0,
                    "udev が受け取り、/dev を作って属性を付ける。"),
                new("WSL のカーネルで Hyper-V のドライバーが lsmod に出ないわけは？", ["カーネルに組み込まれているから", "無いから", "隠しているから"], 0,
                    "modules.builtin に hv_storvsc などが載っていた。"),
            ],
            Terms =
            [
                new("modalias", "機器の種類を表す名札の文字列。ドライバー選びに使う。", 6),
                new("uevent", "機器の追加や削除をカーネルがユーザー空間に知らせるイベント。", 6),
                new("udev", "uevent を受けて /dev を作り、名前や属性を付けるデーモン (systemd-udevd)。", 6),
                new("coldplug", "起動前からある機器のイベントを出し直させること (udevadm trigger)。", 6),
                new("組み込みとモジュール", "ドライバーをカーネルに入れておくか (=y)、あとで読み込むか (=m)。", 6),
            ],
        },
        new Stage
        {
            No = 7, Title = "I/O の旅", MapName = "I/O の谷", Phase = Phase.Kernel,
            Goal = "read() からディスクまでの層と、実際の読み取りを見る",
            Beats =
            [
                new("l7_read", Pico, "アプリが read() を呼ぶと、システムコールでカーネルへ。VFS が受け、ページキャッシュに無ければ ext4 がディスクのどこを読むか決める。"),
                new("l7_block", "カーネル", "ブロック層 (blk-mq) が要求をまとめ、SCSI の sd ドライバー → hv_storvsc → VMBus と渡す。この VM の I/O スケジューラは {sched}。"),
                new("l7_host", Pico, "VMBus の先は Windows。ホストが VHDX ファイルを読み、結果を VM に返す。物理 PC なら NVMe のドライバーが直接 SSD に頼む。"),
                new("l7_dd", Pico, "実験: {dd.distro} でルートのディスクを {dd.mb}MB 直接読んだ。読み取りは {dd.reads} 回分増え、{dd.ms} ミリ秒かかった。"),
                new("l7_irq", "カーネル", "読み終わった知らせは、同じ間にハイパーバイザーのコールバック割り込みが {dd.hyp} 回増えて届いていた。物理 PC なら MSI-X で届く。"),
            ],
            Quiz =
            [
                new("ファイルの種類の違いを吸収する層は？", ["VFS", "BIOS", "udev"], 0,
                    "Virtual File System。ext4 などの上に共通の入口を作る。"),
                new("WSL の VM でディスクの要求を Windows に届けるドライバーは？", ["hv_storvsc", "nvme", "ahci"], 0,
                    "sd → hv_storvsc → VMBus → ホストの VHDX。"),
                new("一度読んだファイルを覚えておく仕組みは？", ["ページキャッシュ", "スワップ", "dmesg"], 0,
                    "実験ではキャッシュを避けるため iflag=direct で読んだ。"),
            ],
            Terms =
            [
                new("VFS", "Virtual File System。ファイルシステムの違いを吸収する共通の層。", 7),
                new("ページキャッシュ", "読んだファイルの中身をメモリに覚えておく仕組み。", 7),
                new("blk-mq", "ブロック層の多重キューの仕組み。要求をまとめて機器へ渡す。", 7),
                new("I/O スケジューラ", "ディスクへの要求の順番を決める係。none・mq-deadline など。", 7),
                new("/proc/diskstats", "ディスクごとの読み書きの回数や量の表。", 7),
            ],
        },
        new Stage
        {
            No = 8, Title = "systemd とターゲット", MapName = "ユニットの国", Phase = Phase.UserMode,
            Goal = "PID 1 がサービスを起こす順番を、実際の記録で見る",
            Beats =
            [
                new("l8_pid1", "systemd", "私は systemd、ディストリの PID 1 だ。{sd.distro} では版 {sd.ver}、ユニットを {units.total} 個知っている。サービスもマウントもタイマーもユニットだ。"),
                new("l8_targets", "systemd", "ユニットは目印 (ターゲット) に向かって並ぶ。sysinit.target → basic.target → multi-user.target → graphical.target の順に届く。"),
                new("l8_deps", "systemd", "Requires は『必須』、Wants は『あれば』、After は『順番だけ』。{sd.distro} の nginx は php-fpm を Wants していた。"),
                new("l8_chain", Pico, "critical-chain で一番遅い道を見ると、{chain.text}。ユーザー空間は {sd.time} 秒で終わっていた。"),
                new("l8_blame", Pico, "blame は 1 つずつの所要時間。一番長かったのは {blame.top}。ただし同時に進むので、足し算が全体の時間にはならない。"),
                new("l8_order", "systemd", "実験: 起動の記録 (ジャーナル) から順番を読むと、{order.text}。VM の起動から数えた秒だ。"),
            ],
            Quiz =
            [
                new("『順番だけ』を指定するのは？", ["After", "Requires", "Wants"], 0,
                    "After は順番だけ。依存させるには Requires か Wants も書く。"),
                new("サービスがそろったことを表すターゲットは？", ["multi-user.target", "sysinit.target", "sound.target"], 0,
                    "その次が graphical.target。"),
                new("一番遅い依存の鎖を表示するのは？", ["systemd-analyze critical-chain", "lsmod", "dmesg"], 0,
                    "blame は 1 つずつの時間、critical-chain は鎖。"),
            ],
            Terms =
            [
                new("systemd", "多くのディストリの PID 1。ユニットの依存関係にそって並行に起こす。", 8),
                new("ユニット", "systemd が扱う単位。.service・.mount・.socket・.target など。", 8),
                new("ターゲット", "ユニットのまとまりと起動の目印。multi-user.target など。", 8),
                new("After / Requires / Wants", "順番だけ / 必須の依存 / ゆるい依存。", 8),
                new("journal", "systemd-journald が集める記録。journalctl で読む。", 8),
            ],
        },
        new Stage
        {
            No = 9, Title = "ミドルウェアの町", MapName = "データの城", Phase = Phase.Middleware,
            Goal = "PostgreSQL・nginx・Zabbix のプロセスの形を見る",
            Beats =
            [
                new("l9_postmaster", "PostgreSQL", "私は PostgreSQL。{pg.distro} では PID {pg.pid} の postmaster が親になり、checkpointer・walwriter などの係 {pg.aux} 人を子として持っていた。"),
                new("l9_fork", "PostgreSQL", "実験: psql で 1 本つなぐと、私は接続のために子プロセスを 1 つ作る。新しいバックエンドは PID {fork.backend}、親は {fork.pm} だった。"),
                new("l9_io", "PostgreSQL", "版 18 の私は io worker という非同期 I/O の係を持つ。{pg18.distro} では {pg18.io} 人いた。版 {pg.oldver} の {pg.distro} には居ない。"),
                new("l9_nginx", Pico, "nginx は master と worker に分かれる。{web.distro} では worker が {nginx.workers} 人。設定は worker_processes {nginx.auto} で、CPU の数 ({cpus}) と同じだ。"),
                new("l9_php", Pico, "PHP は php-fpm が担う。master の下にプール {php.pools} があり、それぞれ 5 人ずつ待機していた。nginx から FastCGI で頼まれる。"),
                new("l9_zabbix", Pico, "Zabbix サーバーは役割ごとに {zbx.count} 個のプロセスに分かれ、PostgreSQL に {pg.zbx} 本つないでいた。接続ごとに子が増えるのが見える。"),
            ],
            Quiz =
            [
                new("PostgreSQL が接続ごとに作るものは？", ["子プロセス (バックエンド)", "スレッドだけ", "新しい VM"], 0,
                    "postmaster が fork して、接続ごとにバックエンドができる。"),
                new("nginx の worker_processes auto の意味は？", ["CPU の数だけ worker を作る", "1 人だけ", "無限に作る"], 0,
                    "この VM では CPU 4 個に worker 4 人。"),
                new("nginx が PHP を頼む相手は？", ["php-fpm (FastCGI)", "udev", "systemd-journald"], 0,
                    "php-fpm の master の下に、プールごとの worker が待つ。"),
            ],
            Terms =
            [
                new("postmaster", "PostgreSQL の親プロセス。接続を受けて子 (バックエンド) を作る。", 9),
                new("バックエンド", "PostgreSQL で 1 つの接続を受け持つ子プロセス。", 9),
                new("WAL", "先行書き込みログ。変更を先にログへ書き、障害から戻せるようにする。", 9),
                new("nginx の master / worker", "設定を読む親と、実際に接続をさばく子。", 9),
                new("php-fpm", "PHP を動かすプロセスの管理役。プールごとに worker を持つ。", 9),
            ],
        },
        new Stage
        {
            No = 10, Title = "アプリと網", MapName = "アプリの港", Phase = Phase.Middleware,
            Goal = "ポートと名前空間、リクエストの旅で全体をつなぐ",
            Beats =
            [
                new("l10_listen", Pico, "サーバーは listen() でポートを開いて待つ。この VM で待ち受けていたのは {ports}。"),
                new("l10_shared", Pico, "実験: {webx.distro} から 80 番にたずねると {webx.server} が答えた。でも持ち主のプロセスは{webx.owner}。ネットワークは共通、PID は別だからだ。"),
                new("l10_request", Pico, "リクエストの旅: TCP → nginx の worker → php-fpm → PostgreSQL のバックエンド → ext4 → hv_storvsc → VMBus → Windows の VHDX。"),
                new("l10_windows", Pico, "Windows の localhost から来た接続は wslrelay が VM に運ぶ (Windows 編で見た)。電源ボタンから、ここまで全部つながった。"),
                new("l10_end", Pico, "電源 → UEFI → ローダー → カーネル → initramfs → sysfs → udev → I/O → systemd → ミドルウェア → アプリ。全行程クリアだ！"),
            ],
            Quiz =
            [
                new("ポートを開いて待つシステムコールは？", ["listen", "fork", "mount"], 0,
                    "socket → bind → listen → accept の順。"),
                new("別のディストリのポートにつながったのに、持ち主のプロセスが見えなかったわけは？", ["PID 名前空間が別だから", "ポートが無いから", "root ではないから"], 0,
                    "ネットワーク名前空間は共通、PID 名前空間は別だった。"),
                new("Windows の localhost から WSL のサービスへ運ぶのは？", ["wslrelay", "GRUB", "udev"], 0,
                    "Windows 編の実機ラボでも 80・5432 などを wslrelay が待ち受けていた。"),
            ],
            Terms =
            [
                new("ソケット", "通信の端点。socket → bind → listen → accept で接続を受ける。", 10),
                new("ポート", "1 つの IP アドレスの中で、相手のプログラムを区別する番号。", 10),
                new("ss", "ソケットの一覧を見るコマンド。-ltnp で待ち受けと持ち主。", 10),
                new("FastCGI", "Web サーバーとアプリのプロセスの間の手順。nginx → php-fpm。", 10),
            ],
        },
    ];
}
