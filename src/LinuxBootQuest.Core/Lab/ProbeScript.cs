namespace LinuxBootQuest.Core.Lab;

/// <summary>
/// WSL のディストリビューションの中で流すシェルスクリプト。
/// 診断は「読むだけ」で、ファイルや設定を書き換えない。出力は 1 行 1 項目の key=value。
/// 複数の値は「;」、値の中の区切りは「|」でつなぐ。
/// </summary>
public static class ProbeScript
{
    /// <summary>各スクリプトの先頭に置く小道具。</summary>
    public const string Prelude = """
        p() { printf '%s=%s\n' "$1" "$(printf '%s' "$2" | tr '\n' ';')"; }
        has() { command -v "$1" >/dev/null 2>&1; }
        """;

    /// <summary>全体を一度に調べる診断スクリプト (数秒)。</summary>
    public const string Probe = Prelude + """

        . /etc/os-release 2>/dev/null
        p os.id "$ID"; p os.name "$PRETTY_NAME"; p os.like "$ID_LIKE"
        p kernel.release "$(uname -r)"
        p kernel.cmdline "$(cat /proc/cmdline)"
        p uptime "$(cut -d' ' -f1 /proc/uptime)"
        p hz "$(getconf CLK_TCK)"
        p cpu.model "$(grep -m1 'model name' /proc/cpuinfo | cut -d: -f2 | sed 's/^ *//')"
        p cpu.count "$(grep -c ^processor /proc/cpuinfo)"
        p mem.kb "$(awk '/^MemTotal:/{print $2}' /proc/meminfo)"

        # --- 起動の記録 (カーネルのリングバッファ。root なら読める)
        p dmesg "$(dmesg 2>/dev/null | grep -E 'Linux version|Command line:|BIOS-e820|DMI not present|DMI:|Hypervisor detected|Hyper-V: Host Build|ACPI: (RSDP|XSDT|FACP|DSDT|APIC|SRAT|MCFG)|smpboot: Total|Memory: |Trying to unpack rootfs|Freeing initrd|PCI host bridge|hv_vmbus: Vmbus version|scsi host0|sd 0:0:0:0: \[sda\] [0-9]|EXT4-fs \(sd[a-z]\): mounted|Freeing unused kernel|Run /init|systemd\[1\]: systemd [0-9]|virtio' | head -45 | tr '|' '/' | tr '\n' '|')"
        p dmesg.count "$(dmesg 2>/dev/null | wc -l)"

        # --- ファームウェアが渡したもの
        p fw.efi "$([ -d /sys/firmware/efi ] && echo yes || echo no)"
        p fw.acpi "$(ls /sys/firmware/acpi/tables 2>/dev/null | grep -v -E '^(data|dynamic)$' | tr '\n' ' ')"
        p fw.dmi "$(cat /sys/class/dmi/id/sys_vendor 2>/dev/null) $(cat /sys/class/dmi/id/product_name 2>/dev/null)"
        p fw.memmap "$(for m in /sys/firmware/memmap/*; do [ -f $m/start ] && printf '%s-%s|%s;' "$(cat $m/start)" "$(cat $m/end)" "$(cat $m/type)"; done)"

        # --- 最初のプロセスたち (起動からの経過 = /proc/PID/stat の 22 番目)
        p pid1 "$(cat /proc/1/comm)"
        p pid1.exe "$(readlink /proc/1/exe)"
        p procs.early "$(awk -v hz=$(getconf CLK_TCK) '{ i = index($0, "("); j = 0; for (k = length($0); k > 0; k--) if (substr($0, k, 1) == ")") { j = k; break } ; c = substr($0, i + 1, j - i - 1); n = split(substr($0, j + 2), a, " "); printf "%.2f|%s|%s|%s\n", a[20] / hz, $1, a[2], c }' /proc/[0-9]*/stat 2>/dev/null | sort -t'|' -k1,1n -k2,2n | head -18 | tr '\n' ';')"
        p procs.count "$(ls -d /proc/[0-9]* | wc -l)"
        p ns.net "$(readlink /proc/1/ns/net)"
        p ns.pid "$(readlink /proc/1/ns/pid)"

        # --- デバイス (sysfs)
        p buses "$(for b in /sys/bus/*; do printf '%s:%s ' "${b##*/}" "$(ls $b/devices 2>/dev/null | wc -l)"; done)"
        p vmbus "$(for d in /sys/bus/vmbus/devices/*; do printf '%s|%s\n' "$(basename "$(readlink $d/driver)" 2>/dev/null)" "$(cat $d/class_id 2>/dev/null)"; done | sort | uniq -c | awk '{print $2 "|" $1}' | tr '\n' ';')"
        p pci "$(for d in /sys/bus/pci/devices/*; do [ -e $d/vendor ] && printf '%s|%s|%s|%s|%s;' "${d##*/}" "$(cat $d/vendor)" "$(cat $d/device)" "$(cat $d/class)" "$(basename "$(readlink $d/driver)" 2>/dev/null)"; done)"
        p virtio "$(for v in /sys/bus/virtio/devices/*; do [ -e $v/device ] && printf '%s|%s|%s;' "${v##*/}" "$(cat $v/device)" "$(basename "$(readlink $v/driver)" 2>/dev/null)"; done)"
        root=$(findmnt -no SOURCE / 2>/dev/null | head -1); rdev=${root#/dev/}
        p root.dev "$root"
        p root.fs "$(findmnt -no FSTYPE / | head -1)"
        p blocks "$(for b in /sys/block/sd*; do [ -e $b ] && printf '%s|%s;' "${b##*/}" "$(cat $b/size)"; done)"
        if [ -e /sys/block/$rdev ]; then
          d=$(readlink -f /sys/block/$rdev); chain=""
          while [ "$d" != /sys/devices ] && [ "$d" != / ]; do
            drv=$(basename "$(readlink $d/driver)" 2>/dev/null); sub=$(basename "$(readlink $d/subsystem)" 2>/dev/null)
            chain="$chain${d##*/}|$sub|$drv;"; d=${d%/*}
          done
          p root.chain "$chain"
          p root.stat "$(cat /sys/block/$rdev/stat | tr -s ' ' | sed 's/^ //')"
          p root.sched "$(cat /sys/block/$rdev/queue/scheduler 2>/dev/null)"
        fi
        for d in /sys/bus/vmbus/devices/*; do [ "$(basename "$(readlink $d/driver)" 2>/dev/null)" = hv_storvsc ] && { p storvsc.modalias "$(cat $d/modalias)"; break; }; done
        p modules "$(cut -d' ' -f1 /proc/modules | tr '\n' ' ')"
        p modules.builtin "$(wc -l < /lib/modules/$(uname -r)/modules.builtin 2>/dev/null)"
        p builtin.hv "$(grep -o -E 'hv_[a-z_]+|hyperv[a-z_]*|dxgkrnl|virtio_[a-z]+' /lib/modules/$(uname -r)/modules.builtin 2>/dev/null | sort -u | tr '\n' ' ')"
        p udev.db "$(ls /run/udev/data 2>/dev/null | wc -l)"
        p udevd "$(pgrep -x systemd-udevd >/dev/null 2>&1 && echo running || echo none)"
        p dev.fs "$(findmnt -no FSTYPE /dev 2>/dev/null | head -1)"
        p dev.count "$(find /dev -maxdepth 1 2>/dev/null | wc -l)"
        p irq "$(grep -v '^ *CPU' /proc/interrupts | awk '{s=0; for(i=2;i<=NF;i++){ if ($i ~ /^[0-9]+$/) s+=$i; else break }; n=$1; $1=""; for(j=2;j<i;j++) $j=""; sub(/^ +/, ""); print s "|" n "|" $0}' | sort -t'|' -k1,1nr | head -10 | tr '\n' ';')"

        # --- systemd
        if [ "$(cat /proc/1/comm)" = systemd ]; then
          p systemd "$(systemctl --version 2>/dev/null | head -n1)"
          p sd.default "$(systemctl get-default 2>/dev/null)"
          p sd.time "$(systemd-analyze 2>/dev/null | head -n1)"
          p sd.chain "$(systemd-analyze critical-chain --no-pager 2>/dev/null | grep -E '@|\+' | sed 's/^[^a-zA-Z0-9-]*//' | head -16 | tr '\n' ';')"
          p sd.blame "$(systemd-analyze blame --no-pager 2>/dev/null | head -10 | sed 's/^ *//' | tr '\n' ';')"
          p sd.units "$(systemctl list-units --all --no-legend --plain --no-pager 2>/dev/null | awk '{n=$1; sub(/.*\./, "", n); c[n]++} END {for (k in c) printf "%s:%d ", k, c[k]}')"
          p sd.running "$(systemctl list-units --type=service --state=running --no-legend --plain --no-pager 2>/dev/null | wc -l)"
          p sd.failed "$(systemctl list-units --state=failed --no-legend --plain --no-pager 2>/dev/null | wc -l)"
          p sd.targets "$(systemctl list-units --type=target --state=active --no-legend --plain --no-pager 2>/dev/null | awk '{print $1}' | tr '\n' ' ')"
          for u in postgresql nginx php-fpm httpd zabbix-server zabbix-agent2 redmine; do
            st=$(systemctl show -p ActiveState --value $u.service 2>/dev/null)
            [ "$st" = active ] && p "unit.$u" "$(systemctl show -p After,Requires,Wants,MainPID,ActiveEnterTimestampMonotonic $u.service 2>/dev/null | tr '\n' '|')"
          done
        fi

        # --- ミドルウェアとアプリ
        p mw.procs "$(ps -eo pid=,ppid=,user=,args= 2>/dev/null | grep -E 'postgres|postmaster|nginx|php-fpm|httpd|zabbix_|puma|ruby|mysqld|mariadbd|redis-server|sshd' | grep -v grep | head -90 | awk '{pid=$1; pp=$2; u=$3; $1=$2=$3=""; sub(/^ +/, ""); print pid "|" pp "|" u "|" substr($0, 1, 56)}' | tr '\n' ';')"
        p listen "$(ss -ltnpH 2>/dev/null | awk '{ a = $4; pr = ""; if (match($0, /users:\(\("[^"]+",pid=[0-9]+/)) { s = substr($0, RSTART + 9, RLENGTH - 9); gsub(/"/, "", s); sub(/,pid=/, ":", s); pr = s }; print a "|" pr }' | sort -u | tr '\n' ';')"
        p zbx.types "$(ps -eo args= 2>/dev/null | grep '^/usr/sbin/zabbix_server: ' | sed 's/^[^:]*: //; s/ #.*//; s/ \[.*//' | sort | uniq -c | sort -rn | awk '{c=$1; $1=""; sub(/^ /, ""); printf "%s:%d;", $0, c}')"
        p nginx.workers "$(grep -m1 -E '^ *worker_processes' /etc/nginx/nginx.conf 2>/dev/null | tr -d ';' | awk '{print $2}')"
        has postgres && p pg.version "$(postgres --version 2>/dev/null)"
        has psql && p psql "$(psql --version 2>/dev/null)"
        has nginx && p nginx.version "$(nginx -v 2>&1)"
        p end ok
        """;

    public sealed record Experiment(string Id, string Title, string Purpose, string Script, int ExpectedSeconds);

    public static readonly IReadOnlyList<Experiment> Experiments =
    [
        new("pgfork", "PostgreSQL の接続の実験", "psql で 1 本つなぎ、postmaster が接続ごとに子プロセス (バックエンド) を作ることを見る",
            Prelude + """

            has psql || { p error 'psql がありません'; exit 0; }
            pm=$(ps -eo pid=,ppid=,comm= | awk '$2 == 1 && ($3 == "postgres" || $3 == "postmaster") { print $1; exit }')
            [ -n "$pm" ] || { p error 'PostgreSQL が動いていません'; exit 0; }
            p postmaster "$pm"
            p before "$(ps -o pid= --ppid $pm | wc -l)"
            su postgres -c "psql -Atc \"select 'backend=' || pg_backend_pid() || '|' || current_setting('port') || '|' || current_setting('server_version'), pg_sleep(1.5)\"" 2>&1 | sed 's/|$//' &
            sleep 0.8
            ps -o pid=,ppid=,args= --ppid $pm | awk '{pid=$1; pp=$2; $1=$2=""; sub(/^ +/, ""); print "child=" pid "|" pp "|" substr($0, 1, 60)}' | head -40
            wait
            p after "$(ps -o pid= --ppid $pm | wc -l)"
            """, 4),
        new("dd", "ディスクを読む実験", "ルートのディスクを 32MB だけ直接読み (iflag=direct)、/proc/diskstats と割り込みの増え方を見る",
            Prelude + """

            root=$(findmnt -no SOURCE / | head -1); dev=${root#/dev/}
            [ -e /sys/block/$dev/stat ] || { p error "ブロックデバイスが見つかりません ($root)"; exit 0; }
            irq() { grep -E '^ *(HYP|HVS|CAL|RES):' /proc/interrupts | awk '{s=0; for(i=2;i<=NF;i++){ if ($i ~ /^[0-9]+$/) s+=$i; else break }; printf "%s%d ", $1, s}'; }
            p dev "$dev"
            p stat0 "$(cat /sys/block/$dev/stat | tr -s ' ' | sed 's/^ //')"
            p irq0 "$(irq)"
            t0=$(date +%s%N)
            dd if=$root of=/dev/null bs=1M count=32 iflag=direct skip=$(( $(date +%s) % 200 )) 2>&1 | tail -1 | sed 's/^/dd=/'
            t1=$(date +%s%N)
            p stat1 "$(cat /sys/block/$dev/stat | tr -s ' ' | sed 's/^ //')"
            p irq1 "$(irq)"
            p ms "$(( (t1 - t0) / 1000000 ))"
            """, 3),
        new("udev", "udev とドライバーの実験", "ルートのディスクを udev がどう見ているか (属性) と、modalias からドライバーを引けるかを見る",
            Prelude + """

            root=$(findmnt -no SOURCE / | head -1)
            has udevadm || { p error 'udevadm がありません'; exit 0; }
            udevadm info --query=property --name=$root 2>/dev/null | grep -E '^(DEVPATH|DEVNAME|DEVTYPE|SUBSYSTEM|MAJOR|MINOR|ID_BUS|ID_MODEL|ID_TYPE|ID_FS_TYPE|ID_PATH|TAGS)=' | sed 's/^/prop=/'
            for d in /sys/bus/vmbus/devices/*; do
              drv=$(basename "$(readlink $d/driver)" 2>/dev/null)
              case "$drv" in hv_storvsc|hv_netvsc|hv_balloon|hv_utils|hv_pci|dxgkrnl)
                a=$(cat $d/modalias)
                r=$(modprobe -R "$a" 2>/dev/null | head -1)
                p alias "$drv|$a|$r" ;;
              esac
            done | sort -u
            p walk "$(udevadm info --attribute-walk --name=$root 2>/dev/null | grep -E 'looking at (parent )?device|DRIVERS?==' | sed 's/^ *//' | head -20 | tr '\n' '|')"
            """, 3),
        new("web", "Web の実験", "localhost の 80・3000・8080 番に HTTP でつなぎ、応答と、その窓口のプロセスがこのディストリから見えるかを見る",
            Prelude + """

            for port in 80 3000 8080; do
              owner=$(ss -ltnpH "sport = :$port" 2>/dev/null | grep -o 'users:(("[^"]*",pid=[0-9]*' | head -1 | sed 's/users:(("//; s/",pid=/:/')
              if has curl; then
                r=$(curl -s -o /dev/null -m 3 -D - -w 'code=%{http_code} time=%{time_total}' http://127.0.0.1:$port/ 2>/dev/null | tr -d '\r' | grep -i -E '^server:|code=' | tr '\n' ' ')
              else
                r="(curl なし)"
              fi
              p web "$port|${owner:-(このディストリからは見えない)}|$r"
            done
            """, 6),
        new("order", "起動の順番の実験", "この起動のジャーナルから、systemd がユニットを起こした順番と時刻 (起動からの秒) を読む",
            Prelude + """

            [ "$(cat /proc/1/comm)" = systemd ] || { p error 'PID 1 が systemd ではありません'; exit 0; }
            journalctl -b -o short-monotonic --no-pager 2>/dev/null | grep -E 'systemd\[1\]: (Started|Reached target|Mounted|Finished) ' | grep -v -E '\.timer|--timer' | head -45 | sed -E 's/^\[ *([0-9.]+)\].*systemd\[1\]: /ev=\1|/'
            """, 4),
    ];
}
