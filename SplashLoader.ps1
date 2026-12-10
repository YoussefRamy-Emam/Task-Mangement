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

# أيقونة نافذة التحميل
if (Test-Path $iconPath) {
    $form.Icon = New-Object System.Drawing.Icon($iconPath)
}

# عنوان التطبيق
$lblTitle = New-Object System.Windows.Forms.Label
$lblTitle.Text = "Taskify"
$lblTitle.Font = New-Object System.Drawing.Font("Segoe UI", 24, [System.Drawing.FontStyle]::Bold)
$lblTitle.ForeColor = [System.Drawing.Color]::White
$lblTitle.AutoSize = $true
$lblTitle.Location = New-Object System.Drawing.Point(32, 28)
$form.Controls.Add($lblTitle)

# وصف فرعي
$lblSub = New-Object System.Windows.Forms.Label
$lblSub.Text = "Real-Time Team & Task Management System"
$lblSub.Font = New-Object System.Drawing.Font("Segoe UI", 9.5)
$lblSub.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
$lblSub.AutoSize = $true
$lblSub.Location = New-Object System.Drawing.Point(35, 76)
$form.Controls.Add($lblSub)

# نص حالة التحميل
$lblStatus = New-Object System.Windows.Forms.Label
$lblStatus.Text = "Initializing environment..."
$lblStatus.Font = New-Object System.Drawing.Font("Segoe UI", 9.5)
$lblStatus.ForeColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
$lblStatus.Size = New-Object System.Drawing.Size(415, 22)
$lblStatus.Location = New-Object System.Drawing.Point(35, 132)
$form.Controls.Add($lblStatus)

# شريط التحميل (ProgressBar)
$progress = New-Object System.Windows.Forms.ProgressBar
$progress.Location = New-Object System.Drawing.Point(35, 160)
$progress.Size = New-Object System.Drawing.Size(410, 14)
$progress.Style = "Marquee"
$progress.MarqueeAnimationSpeed = 25
$form.Controls.Add($progress)

# مؤقت تشغيل البناء في الخلفية بدون تجميد شاشة التحميل
$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 300
$timer.Add_Tick({
    $timer.Stop()
    $lblStatus.Text = "Restoring packages & building Taskify (Server + Client)..."
    [System.Windows.Forms.Application]::DoEvents()

    # البحث التلقائي عن MSBuild
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $msbuild = $null
    if (Test-Path $vswhere) {
        $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
    }

    # تنفيذ البناء في الخلفية
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.CreateNoWindow = $true
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true

    if ($msbuild -and (Test-Path $msbuild)) {
        $psi.FileName = $msbuild
        $psi.Arguments = "/t:Restore,Build /p:Configuration=Debug /nologo /verbosity:minimal"
    } else {
        $psi.FileName = "dotnet"
        $psi.Arguments = "build --configuration Debug"
    }

    $proc = [System.Diagnostics.Process]::Start($psi)
    while (-not $proc.HasExited) {
        [System.Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 50
    }

    if ($proc.ExitCode -ne 0) {
        $errOutput = $proc.StandardError.ReadToEnd()
        if ([string]::IsNullOrWhiteSpace($errOutput)) {
            $errOutput = $proc.StandardOutput.ReadToEnd()
        }
        $form.TopMost = $false
        [System.Windows.Forms.MessageBox]::Show("Build failed. Please check Visual Studio Error List.`n`n$errOutput", "Taskify Build Error", "OK", "Error")
        $form.Close()
        return
    }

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