Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# البحث عن ملف الحل (.slnx أو .sln) في المجلد الحالي أو المجلدات الأب
$slnFile = $null
$searchDir = $ScriptDir
for ($i = 0; $i -lt 3; $i++) {
    if ([string]::IsNullOrWhiteSpace($searchDir)) { break }
    $foundSln = Get-ChildItem -Path $searchDir -File -ErrorAction SilentlyContinue |
                Where-Object { $_.Extension -in ".slnx", ".sln" } |
                Select-Object -First 1
    if ($foundSln) {
        $slnFile = $foundSln
        break
    }
    $parent = Split-Path -Parent $searchDir
    if ($parent -eq $searchDir) { break }
    $searchDir = $parent
}

$RootDir = if ($slnFile) { $slnFile.DirectoryName } else { $ScriptDir }
Set-Location $RootDir

# إزالة علامة الحظر (Mark of the Web) عن جميع الملفات المحمّلة من GitHub تلقائياً
Get-ChildItem -Path $RootDir -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue

# إغلاق أي نسخة سابقة مفتوحة من السيرفر أو العميل
Get-Process -Name "TaskifyServer", "Task-Mangement" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

# تحديد مسار الأيقونة
$iconPath = Join-Path $RootDir "Icon.ico"
if (-not (Test-Path $iconPath)) {
    $iconPath = Join-Path $RootDir "Task-Mangement\Icon.ico"
}

# إنشاء أو تحديث اختصار Taskify app بمسار الجهاز الحالي وأيقونة البرنامج
$shortcutPath = Join-Path $RootDir "Taskify app.lnk"
$batPath = Join-Path $ScriptDir "Run_Taskify.bat"
if (-not (Test-Path $batPath)) {
    $batPath = Join-Path $RootDir "Run_Taskify.bat"
}

try {
    $ws = New-Object -ComObject WScript.Shell
    $sc = $ws.CreateShortcut($shortcutPath)
    $sc.TargetPath = $batPath
    $sc.WorkingDirectory = $RootDir
    if (Test-Path $iconPath) {
        $sc.IconLocation = "$iconPath,0"
    }
    $sc.Save()
} catch { }

# إنشاء نافذة التحميل (Splash Screen)
$form = New-Object System.Windows.Forms.Form
$form.Size = New-Object System.Drawing.Size(480, 235)
$form.StartPosition = "CenterScreen"
$form.FormBorderStyle = "None"
$form.BackColor = [System.Drawing.Color]::FromArgb(27, 37, 64)
$form.TopMost = $true

if (Test-Path $iconPath) {
    $form.Icon = New-Object System.Drawing.Icon($iconPath)
}

$lblTitle = New-Object System.Windows.Forms.Label
$lblTitle.Text = "Taskify"
$lblTitle.Font = New-Object System.Drawing.Font("Segoe UI", 24, [System.Drawing.FontStyle]::Bold)
$lblTitle.ForeColor = [System.Drawing.Color]::White
$lblTitle.AutoSize = $true
$lblTitle.Location = New-Object System.Drawing.Point(32, 26)
$form.Controls.Add($lblTitle)

$lblSub = New-Object System.Windows.Forms.Label
$lblSub.Text = "Real-Time Team & Task Management System"
$lblSub.Font = New-Object System.Drawing.Font("Segoe UI", 9.5)
$lblSub.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
$lblSub.AutoSize = $true
$lblSub.Location = New-Object System.Drawing.Point(35, 74)
$form.Controls.Add($lblSub)

$lblStatus = New-Object System.Windows.Forms.Label
$lblStatus.Text = "Initializing environment..."
$lblStatus.Font = New-Object System.Drawing.Font("Segoe UI", 9.5)
$lblStatus.ForeColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
$lblStatus.Size = New-Object System.Drawing.Size(415, 22)
$lblStatus.Location = New-Object System.Drawing.Point(35, 130)
$form.Controls.Add($lblStatus)

# شريط تحميل رقمي يتحرك بسلاسة أثناء التنفيذ
$progress = New-Object System.Windows.Forms.ProgressBar
$progress.Location = New-Object System.Drawing.Point(35, 160)
$progress.Size = New-Object System.Drawing.Size(410, 16)
$progress.Style = "Continuous"
$progress.Minimum = 0
$progress.Maximum = 100
$progress.Value = 10
$form.Controls.Add($progress)

function Update-Progress($percent, $text) {
    $lblStatus.Text = $text
    if ($percent -ge 0 -and $percent -le 100) {
        $progress.Value = $percent
    }
    [System.Windows.Forms.Application]::DoEvents()
}

function Run-HiddenProcess($fileName, $arguments, $startPct, $endPct, $statusMsg) {
    $outFile = [System.IO.Path]::GetTempFileName()
    $errFile = [System.IO.Path]::GetTempFileName()

    $proc = Start-Process -FilePath $fileName `
                          -ArgumentList $arguments `
                          -WorkingDirectory $RootDir `
                          -WindowStyle Hidden `
                          -RedirectStandardOutput $outFile `
                          -RedirectStandardError $errFile `
                          -PassThru

    $currentPct = [double]$startPct
    $elapsedMs = 0
    $timeoutMs = 180000

    while (-not $proc.HasExited) {
        if ($currentPct -lt ($endPct - 2)) {
            $currentPct += 0.4
            Update-Progress ([int]$currentPct) $statusMsg
        } else {
            [System.Windows.Forms.Application]::DoEvents()
        }
        Start-Sleep -Milliseconds 100
        $elapsedMs += 100

        if ($elapsedMs -ge $timeoutMs) {
            try { $proc.Kill() } catch { }
            Remove-Item $outFile, $errFile -Force -ErrorAction SilentlyContinue
            return @{
                ExitCode = -1
                Output   = ""
                Error    = "Operation timed out after 3 minutes: $fileName $arguments"
            }
        }
    }

    Update-Progress $endPct $statusMsg
    $outText = Get-Content $outFile -Raw -ErrorAction SilentlyContinue
    $errText = Get-Content $errFile -Raw -ErrorAction SilentlyContinue
    Remove-Item $outFile, $errFile -Force -ErrorAction SilentlyContinue

    return @{
        ExitCode = $proc.ExitCode
        Output   = $outText
        Error    = $errText
    }
}

function Find-MSBuildPath {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) { return $found }
    }

    $candidates = @(
        "$env:ProgramFiles\Microsoft Visual Studio\18\Insiders\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
        "D:\Program Files\Microsoft Visual Studio\18\Insiders\MSBuild\Current\Bin\MSBuild.exe",
        "D:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    )
    foreach ($path in $candidates) {
        if (Test-Path $path) { return $path }
    }
    return $null
}

$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 250
$timer.Add_Tick({
    $timer.Stop()

    if (-not $slnFile) {
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("Solution file (.sln / .slnx) not found in:`n$ScriptDir", "Taskify Error", "OK", "Error")
        $form.Close()
        return
    }

    # 1. استعادة حزم NuGet تلقائياً إذا كانت الحزم الأساسية ناقصة
    $packagesDir = Join-Path $RootDir "packages"
    $checkTuple = Join-Path $packagesDir "System.ValueTuple.4.6.2"
    $checkSql   = Join-Path $packagesDir "Microsoft.Data.SqlClient.SNI.8.0.0"

    if (-not (Test-Path $checkTuple) -or -not (Test-Path $checkSql)) {
        Update-Progress 15 "Downloading NuGet package manager..."

        $nugetExe = Join-Path $env:TEMP "nuget.exe"
        if (-not (Test-Path $nugetExe)) {
            try {
                [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
                $wc = New-Object System.Net.WebClient
                $wc.DownloadFile("https://dist.nuget.org/win-x86-commandline/latest/nuget.exe", $nugetExe)
            } catch {
                $form.TopMost = $false
                [System.Windows.Forms.MessageBox]::Show("Failed to download nuget.exe. Please check your internet connection or restore NuGet packages in Visual Studio.", "NuGet Error", "OK", "Error")
                $form.Close()
                return
            }
        }

        $clientPkgConfig = Join-Path $RootDir "Task-Mangement\packages.config"
        $restoreTarget = if ($slnFile.Extension -eq ".slnx" -and (Test-Path $clientPkgConfig)) {
            "`"$clientPkgConfig`" -PackagesDirectory `"$packagesDir`""
        } else {
            "`"$($slnFile.FullName)`""
        }

        $restoreRes = Run-HiddenProcess $nugetExe "restore $restoreTarget -NonInteractive" 20 50 "Restoring NuGet packages (first-time setup)..."
        $packagesRestored = (Test-Path $checkTuple) -and (Test-Path $checkSql)

        if ($restoreRes.ExitCode -ne 0 -and -not $packagesRestored) {
            $form.TopMost = $false
            [System.Windows.Forms.MessageBox]::Show("NuGet Restore failed:`n`n$($restoreRes.Error)`n$($restoreRes.Output)", "Restore Error", "OK", "Error")
            $form.Close()
            return
        }
    } else {
        Update-Progress 45 "Packages verified. Preparing build..."
    }

    # 2. البحث عن MSBuild وبناء المشروع
    $msbuild = Find-MSBuildPath
    if (-not $msbuild) {
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("MSBuild (Visual Studio) was not found on this PC. Please install Visual Studio with '.NET desktop development'.", "MSBuild Not Found", "OK", "Error")
        $form.Close()
        return
    }

    $serverExe = Join-Path $RootDir "TaskifyServer\bin\Debug\TaskifyServer.exe"
    $clientExe = Join-Path $RootDir "Task-Mangement\bin\Debug\Task-Mangement.exe"

    $buildRes = Run-HiddenProcess $msbuild "`"$($slnFile.FullName)`" /p:Configuration=Debug /nologo /clp:ErrorsOnly" 50 85 "Building Taskify (Server + Client)..."

    $executablesReady = (Test-Path $serverExe) -and (Test-Path $clientExe)

    if ($buildRes.ExitCode -ne 0 -and -not $executablesReady) {
        $errOutput = if (-not [string]::IsNullOrWhiteSpace($buildRes.Error)) { $buildRes.Error } else { $buildRes.Output }
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("Build failed:`n`n$errOutput", "Taskify Build Error", "OK", "Error")
        $form.Close()
        return
    }

    # 3. تشغيل السيرفر ثم العميل
    Update-Progress 90 "Starting Taskify TCP Server..."

    if (Test-Path $serverExe) {
        Start-Process -FilePath $serverExe -WorkingDirectory (Split-Path $serverExe)
        Start-Sleep -Milliseconds 1200
    }

    Update-Progress 98 "Launching Taskify Client..."

    if (Test-Path $clientExe) {
        Start-Process -FilePath $clientExe -WorkingDirectory (Split-Path $clientExe)
        Update-Progress 100 "Ready!"
    } else {
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("Client executable not found at: $clientExe", "Launch Error", "OK", "Error")
    }

    Start-Sleep -Milliseconds 500
    $form.Close()
})

$form.Add_Shown({ $timer.Start() })
[void]$form.ShowDialog()