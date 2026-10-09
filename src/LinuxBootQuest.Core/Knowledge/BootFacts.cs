namespace LinuxBootQuest.Core.Knowledge;

/// <summary>
/// 2026-10-09〜10 に調べた事実。出典はそれぞれの URL。docs/調査メモ.md にも同じ内容をまとめている。
/// </summary>
public static class BootFacts
{
    /// <summary>ATX 電源の信号とタイミング (Intel ATX3 電源設計ガイド 336521 Rev 2.1a)。</summary>
    public const string AtxSource = "https://cdrdv2-public.intel.com/336521/336521_Rev2p1a.pdf";

    /// <summary>UEFI PI の段階 (TianoCore EDK II)。</summary>
    public static readonly IReadOnlyList<(string Name, string Role)> UefiPhases =
    [
        ("SEC", "リセット直後の土台"),
        ("PEI", "DRAM を初期化"),
        ("DXE", "ドライバーで機器を使えるように"),
        ("BDS", "起動先を選ぶ (BootOrder)"),
        ("TSL", "OS のローダーが動く"),
        ("RT", "OS 動作中 (ランタイムサービス)"),
    ];
    public const string UefiSource = "https://tianocore-docs.github.io/edk2-BuildSpecification/release-1.28/2_design_discussion/23_boot_sequence.html";

    /// <summary>物理 PC で Secure Boot が有効なときの Linux の起動の鎖 (shim の README・Ubuntu の Secure Boot 解説)。</summary>
    public static readonly IReadOnlyList<(string Stage, string File, string CheckedBy)> PhysicalChain =
    [
        ("UEFI", "ファームウェア", "(ROM)"),
        ("shim", "shimx64.efi", "Microsoft UEFI CA の署名"),
        ("GRUB", "grubx64.efi", "ディストリの鍵 (shim の中)"),
        ("カーネル", "vmlinuz", "ディストリの鍵"),
        ("initramfs", "initrd.img など", "(署名なしが多い)"),
    ];
    public const string ShimSource = "https://github.com/rhboot/shim/blob/main/README.md";
    public const string UbuntuSecureBootSource = "https://documentation.ubuntu.com/security/security-features/platform-protections/secure-boot/";

    /// <summary>shim を署名する Microsoft UEFI CA 2011 の期限 (Microsoft KB5062710)。</summary>
    public static readonly DateOnly UefiCa2011Expires = new(2026, 6, 27);
    public const string CertSource = "https://support.microsoft.com/en-us/topic/windows-secure-boot-certificate-expiration-and-ca-updates-7ff40d33-95dc-4c3c-8725-a9b95457578e";

    public const string GrubSource = "https://www.gnu.org/software/grub/manual/grub/grub.html";
    public const string EfiStubSource = "https://docs.kernel.org/admin-guide/efi-stub.html";
    public const string UkiSource = "https://uapi-group.org/specifications/specs/unified_kernel_image/";

    /// <summary>initramfs を作る道具 (ディストリごと)。</summary>
    public static readonly IReadOnlyList<(string Tool, string Who)> InitramfsTools =
    [
        ("dracut", "Fedora・RHEL 系 (AlmaLinux・Oracle Linux)・openSUSE。Ubuntu も 25.10 から"),
        ("initramfs-tools", "Debian・25.04 までの Ubuntu"),
    ];
    public const string DracutSource = "https://man7.org/linux/man-pages/man8/dracut.8.html";
    public const string SwitchRootSource = "https://man7.org/linux/man-pages/man8/switch_root.8.html";
    public const string UbuntuDracutSource = "https://linuxiac.com/ubuntu-25-10-switches-to-dracut-as-default-initramfs-tool/";

    /// <summary>WSL2 の起動 (wsl.dev の技術資料)。</summary>
    public static readonly IReadOnlyList<(string Step, string What)> WslChain =
    [
        ("wslservice", "Windows のサービスが HCS に VM を頼む"),
        ("Hyper-V", "軽量 VM を作り、カーネルと initrd を直接読み込む"),
        ("カーネル", "Linux カーネルが起きる (UEFI・GRUB は通らない)"),
        ("mini_init", "initrd の /init が VM の PID 1"),
        ("ディストリ", "ディストリごとに名前空間を作り、その中で systemd などを起こす"),
    ];
    public const string WslBootSource = "https://wsl.dev/technical-documentation/boot-process/";
    public const string WslMiniInitSource = "https://wsl.dev/technical-documentation/mini_init/";
    public const string WslConfigSource = "https://raw.githubusercontent.com/microsoft/WSL2-Linux-Kernel/linux-msft-wsl-6.6.y/arch/x86/configs/config-wsl";

    /// <summary>systemd の起動の道しるべ (bootup(7))。</summary>
    public static readonly IReadOnlyList<(string Target, string Meaning)> Targets =
    [
        ("local-fs.target", "ファイルシステムのマウントがそろった"),
        ("sysinit.target", "早い段階の初期化が終わった"),
        ("sockets.target / timers.target", "ソケットとタイマーの準備"),
        ("basic.target", "基本の準備がそろった"),
        ("multi-user.target", "サービスがそろった (文字の画面で使える)"),
        ("graphical.target", "画面の環境まで"),
    ];
    public const string BootupSource = "https://man7.org/linux/man-pages/man7/bootup.7.html";
    public const string SpecialSource = "https://man7.org/linux/man-pages/man7/systemd.special.7.html";
    public const string UnitSource = "https://man7.org/linux/man-pages/man5/systemd.unit.5.html";
    public const string AnalyzeSource = "https://man7.org/linux/man-pages/man1/systemd-analyze.1.html";

    /// <summary>VMBus のドライバーの役割 (docs.kernel.org の Hyper-V / VMBus 解説)。</summary>
    public static readonly IReadOnlyDictionary<string, string> VmbusDrivers = new Dictionary<string, string>
    {
        ["hv_storvsc"] = "仮想 SCSI (ディスク)",
        ["hv_netvsc"] = "仮想ネットワーク",
        ["hv_balloon"] = "メモリの出し入れ (バルーン)",
        ["hv_utils"] = "時刻合わせ・停止・生存確認",
        ["hv_sock"] = "Windows との通信路 (hvsocket)",
        ["hv_pci"] = "PCI 機器を VM に見せる",
        ["dxgkrnl"] = "GPU (DirectX の準仮想化)",
        ["(なし)"] = "ドライバーが付いていない",
    };
    public const string VmbusSource = "https://docs.kernel.org/virt/hyperv/vmbus.html";

    /// <summary>virtio の機器の種類の番号 (virtio 1.x 仕様の Device Types)。</summary>
    public static readonly IReadOnlyDictionary<int, string> VirtioTypes = new Dictionary<int, string>
    {
        [1] = "ネットワーク",
        [2] = "ブロック (ディスク)",
        [3] = "コンソール",
        [4] = "乱数",
        [5] = "メモリバルーン",
        [8] = "SCSI",
        [9] = "9P",
        [26] = "ファイルシステム (virtio-fs)",
    };

    public static readonly IReadOnlyDictionary<string, string> PciVendors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["8086"] = "Intel",
        ["10ec"] = "Realtek",
        ["1022"] = "AMD",
        ["10de"] = "NVIDIA",
        ["144d"] = "Samsung",
        ["1414"] = "Microsoft",
        ["1af4"] = "Red Hat (virtio)",
    };

    public static string VendorOf(string ven) => PciVendors.TryGetValue(ven, out var n) ? n : "?";

    /// <summary>ACPI 表の意味。</summary>
    public static readonly IReadOnlyDictionary<string, string> AcpiTables = new Dictionary<string, string>
    {
        ["APIC"] = "割り込みコントローラー (MADT)",
        ["DSDT"] = "機器定義の本体 (AML)",
        ["FACP"] = "固定ハード情報 (FADT)",
        ["FACS"] = "眠りと目覚めの情報",
        ["SRAT"] = "CPU とメモリの配置 (NUMA)",
        ["OEM0"] = "作り手独自の表",
        ["MCFG"] = "PCIe の設定空間",
        ["SSDT"] = "追加の機器定義 (AML)",
        ["HPET"] = "高精度タイマー",
        ["DMAR"] = "Intel の IOMMU",
        ["TPM2"] = "TPM 2.0",
        ["BGRT"] = "起動ロゴ",
        ["FPDT"] = "ファームウェアの起動計測",
    };
    public const string AcpiSource = "https://uefi.org/specs/ACPI/6.5/";

    public const string SysfsSource = "https://docs.kernel.org/admin-guide/sysfs-rules.html";
    public const string DriverModelSource = "https://docs.kernel.org/driver-api/driver-model/binding.html";
    public const string UdevSource = "https://man7.org/linux/man-pages/man7/udev.7.html";
    public const string UdevadmSource = "https://man7.org/linux/man-pages/man8/udevadm.8.html";
    public const string BlkMqSource = "https://docs.kernel.org/block/blk-mq.html";
    public const string VfsSource = "https://docs.kernel.org/filesystems/vfs.html";
    public const string MsiSource = "https://docs.kernel.org/PCI/msi-howto.html";

    /// <summary>PostgreSQL のプロセス (公式文書のアーキテクチャ・監視の章)。</summary>
    public static readonly IReadOnlyDictionary<string, string> PgProcesses = new Dictionary<string, string>
    {
        ["checkpointer"] = "チェックポイント (汚れたページを書き出す区切り)",
        ["background writer"] = "汚れたページを少しずつ書く",
        ["walwriter"] = "WAL (先行書き込みログ) を書く",
        ["autovacuum launcher"] = "掃除 (VACUUM) の係を起こす",
        ["logical replication launcher"] = "論理レプリケーションの係",
        ["logger"] = "ログをファイルに書く",
        ["io worker"] = "非同期 I/O の係 (18 から。io_method = worker)",
    };
    public const string PgArchSource = "https://www.postgresql.org/docs/current/tutorial-arch.html";
    public const string PgPsSource = "https://www.postgresql.org/docs/current/monitoring-ps.html";
    public const string PgResourceSource = "https://www.postgresql.org/docs/current/runtime-config-resource.html";
    public const string ZabbixSource = "https://www.zabbix.com/documentation/current/en/manual/concepts/server";

    /// <summary>ディストリが調べたときに動いていなかったら起こしてしまうことの注意。</summary>
    public const string StartNote = "止まっているディストリを調べると、そのディストリが起動する";
}
