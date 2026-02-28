$content = Get-Content "src/TeleCity.Infrastructure/Services/DailyRecordService.cs" -Raw
$content = $content -replace "Id = 0, CompanyId = balance.CompanyId,", "CompanyId = balance.CompanyId,"
Set-Content "src/TeleCity.Infrastructure/Services/DailyRecordService.cs" -Value $content
