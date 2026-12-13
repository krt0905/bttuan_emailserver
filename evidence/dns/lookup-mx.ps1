# DNS MX Lookup Script
# Usage: .\lookup-mx.ps1
# Performs MX lookups for the three domains required by the assignment.
# Run this on a network with unrestricted DNS (e.g. home network or university network).

$domains = @('gmail.com', 'uit.edu.vn', 'outlook.com')

foreach ($domain in $domains) {
    Write-Host "============================================================" -ForegroundColor Cyan
    Write-Host " MX lookup for: $domain" -ForegroundColor Cyan
    Write-Host "============================================================" -ForegroundColor Cyan

    Write-Host "`n--- nslookup ---`n"
    nslookup -type=MX $domain

    Write-Host "`n--- Resolve-DnsName ---`n"
    try {
        Resolve-DnsName -Name $domain -Type MX -ErrorAction Stop |
            Format-Table Name, Type, TTL, NameExchange, Preference -AutoSize
    } catch {
        Write-Host "FAILED: $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "`nDone. Save this output as evidence/dns/mx-lookup-output.txt" -ForegroundColor Yellow
