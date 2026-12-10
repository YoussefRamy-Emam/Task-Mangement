Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $RootDir

# إنشاء أو تحديث اختصار Taskify app بمسار الجهاز الحالي وأيقونة البرنامج
$shortcutPath = Join-Path $RootDir "Taskify app.lnk"
$batPath = Join-Path $RootDir "Run_Taskify.bat"
$iconPath = Join-Path $RootDir "Task-Mangement\Icon.ico"

$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($shortcutPath)
$sc.TargetPath = $batPath
$sc.WorkingDirectory = $RootDir
if (Test-Path $iconPath) {
    $sc.IconLocation = "$iconPath,0"
}
$sc.Save()

# إنشاء نافذة التحميل (Splash Screen)
$form = New-Object System.Windows.Forms.Form
$form.Size = New-Object System.Drawing.Size(480, 230)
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
$lblTitle.Location = New-Object System.Drawing.Point(32, 28)
$form.Controls.Add($lblTitle)

$lblSub = New-Object System.Windows.Forms.Label
$lblSub.Text = "Real-Time Team & Task Management System"
$lblSub.Font = New-Object System.Drawing.Font("Segoe UI", 9.5)
$lblSub.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
$lblSub.AutoSize = $true
$lblSub.Location = New-Object System.Drawing.Point(35, 76)
$form.Controls.Add($lblSub)

$lblStatus = New-Object System.Windows.Forms.Label
$lblStatus.Text = "Initializing environment..."
$lblStatus.Font = New-Object System.Drawing.Font("Segoe UI", 9.5)
$lblStatus.ForeColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
$lblStatus.Size = New-Object System.Drawing.Size(415, 22)
$lblStatus.Location = New-Object System.Drawing.Point(35, 132)
$form.Controls.Add($lblStatus)

$progress = New-Object System.Windows.Forms.ProgressBar
$progress.Location = New-Object System.Drawing.Point(35, 160)
$progress.Size = New-Object System.Drawing.Size(410, 14)
$progress.Style = "Marquee"
$progress.MarqueeAnimationSpeed = 25
$form.Controls.Add($progress)

# دالة مساعدة لتشغيل العمليات في الخلفية بدون تجميد الشاشة
function Run-HiddenProcess($fileName, $arguments) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $fileName
    $psi.Arguments = $arguments
    $psi.WorkingDirectory = $RootDir
    $psi.CreateNoWindow = $true
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true

    $proc = [System.Diagnostics.Process]::Start($psi)
    while (-not $proc.HasExited) {
        [System.Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 50
    }
    return @{
        ExitCode = $proc.ExitCode
        Output   = $proc.StandardOutput.ReadToEnd()
        Error    = $proc.StandardError.ReadToEnd()
    }
}

$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 300
$timer.Add_Tick({
    $timer.Stop()

    # 1. التأكد من وجود حزم NuGet (packages.config) واستعادتها تلقائياً
    $slnFile = Get-ChildItem -Path $RootDir -Filter "*.sln" | Select-Object -First 1
    $packagesDir = Join-Path $RootDir "packages"

    if ($slnFile -and -not (Test-Path $packagesDir)) {
        $lblStatus.Text = "Downloading NuGet & restoring missing packages..."
        [System.Windows.Forms.Application]::DoEvents()

        $nugetExe = Join-Path $env:TEMP "nuget.exe"
        if (-not (Test-Path $nugetExe)) {
            try {
                [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
                Invoke-WebRequest -Uri "https://dist.nuget.org/win-x86-commandline/latest/nuget.exe" -OutFile $nugetExe -UseBasicParsing
            } catch {
                $form.TopMost = $false
                [System.Windows.Forms.MessageBox]::Show("Failed to download nuget.exe. Please check your internet connection or open the .sln file in Visual Studio and click 'Restore NuGet Packages'.", "NuGet Error", "OK", "Error")
                $form.Close()
                return
            }
        }

        $restoreRes = Run-HiddenProcess $nugetExe "restore `"$($slnFile.FullName)`""
        if ($restoreRes.ExitCode -ne 0) {
            $form.TopMost = $false
            [System.Windows.Forms.MessageBox]::Show("NuGet Restore failed:`n`n$($restoreRes.Error)`n$($restoreRes.Output)", "Restore Error", "OK", "Error")
            $form.Close()
            return
        }
    }

    # 2. البحث عن MSBuild وبناء الحل بالكامل
    $lblStatus.Text = "Building Taskify (Server + Client)..."
    [System.Windows.Forms.Application]::DoEvents()

    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $msbuild = $null
    if (Test-Path $vswhere) {
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
    }

    if ($msbuild -and (Test-Path $msbuild)) {
        $buildRes = Run-HiddenProcess $msbuild "`"$($slnFile.FullName)`" /p:Configuration=Debug /nologo /verbosity:minimal"
    } else {
        $buildRes = Run-HiddenProcess "dotnet" "build `"$($slnFile.FullName)`" --configuration Debug"
    }

    if ($buildRes.ExitCode -ne 0) {
        $errOutput = if ([string]::IsNullOrWhiteSpace($buildRes.Error)) { $buildRes.Output } else { $buildRes.Error }
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("Build failed. Please check Visual Studio Error List.`n`n$errOutput", "Taskify Build Error", "OK", "Error")
        $form.Close()
        return
    }

    # 3. تشغيل السيرفر ثم العميل
    $lblStatus.Text = "Starting Taskify TCP Server..."
    [System.Windows.Forms.Application]::DoEvents()

    $serverExe = Join-Path $RootDir "TaskifyServer\bin\Debug\TaskifyServer.exe"
    $clientExe = Join-Path $RootDir "Task-Mangement\bin\Debug\Task-Mangement.exe"

    if (Test-Path $serverExe) {
        Start-Process -FilePath $serverExe -WorkingDirectory (Split-Path $serverExe)
        Start-Sleep -Milliseconds 1200
    }

    $lblStatus.Text = "Launching Taskify Client..."
    [System.Windows.Forms.Application]::DoEvents()

    if (Test-Path $clientExe) {
        Start-Process -FilePath $clientExe -WorkingDirectory (Split-Path $clientExe)
    } else {
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("Client executable not found at: $clientExe", "Launch Error", "OK", "Error")
    }

    Start-Sleep -Milliseconds 600
    $form.Close()
})

$form.Add_Shown({ $timer.Start() })
[void]$form.ShowDialog()