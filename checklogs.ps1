$logFiles = Get-ChildItem -Path 'C:\Users\aabbc\AppData\Roaming\TeleCityDashboard\logs' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($logFiles) {
    Get-Content $logFiles.FullName -Tail 20
}
