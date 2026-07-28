# Smoke test for AIAssistant.API
# Run the backend first:  dotnet run --project AIAssistant.API
# Then in another shell:  .\smoke-test.ps1
#
# Continues past failures and prints a summary at the end. Returns non-zero
# exit code if any step failed.

$base = 'http://localhost:5059'
$script:failures = @()
$script:skipAi = $false

function J([Parameter(ValueFromPipeline=$true)]$obj) { $obj | ConvertTo-Json -Depth 6 }

function Step([string]$label) {
    Write-Host ""
    Write-Host "=== $label ===" -ForegroundColor Cyan
}

function TryStep([string]$label, [scriptblock]$action) {
    Step $label
    try {
        & $action
    } catch {
        $code = $null
        try { if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode } } catch {}
        $msg = $_.Exception.Message
        $suffix = if ($code) { " ($code)" } else { "" }
        Write-Host ("FAILED" + $suffix + ": " + $msg) -ForegroundColor Red
        if ($code -eq 503) {
            Write-Host "  Hint: no AI provider available. Set a valid Groq key in appsettings.Development.json or start Ollama." -ForegroundColor Yellow
        } elseif ($code -eq 401) {
            Write-Host "  Hint: auth token rejected. Did the backend restart since the token was issued?" -ForegroundColor Yellow
        }
        $script:failures += "$label -> $msg"
    }
}

# 1. Status check (anonymous)
TryStep "AI provider status" {
    $status = Invoke-RestMethod -Method GET -Uri "$base/api/assistant/status"
    $status | Format-List
    if ($status.activeProvider -eq 'none') {
        Write-Host "WARNING: no AI provider available. AI tests will be SKIPPED." -ForegroundColor Yellow
        $script:skipAi = $true
    }
}

# 2. Register a fresh test user
$email = "smoke-$(Get-Date -Format 'yyyyMMddHHmmss')@test.local"
$script:auth = $null
TryStep "Register $email" {
    $body = @{ email = $email; fullName = 'Smoke Test'; password = 'test1234' }
    $script:auth = Invoke-RestMethod -Method POST -Uri "$base/api/auth/register" `
        -ContentType 'application/json' -Body (J $body)
    $tokenPrefix = $script:auth.accessToken.Substring(0, [Math]::Min(20, $script:auth.accessToken.Length))
    Write-Host "User id: $($script:auth.user.id), token starts: $tokenPrefix..."
}

if (-not $script:auth) {
    Write-Host ""
    Write-Host "Cannot continue without auth. Aborting." -ForegroundColor Red
    exit 1
}

$headers = @{ Authorization = "Bearer $($script:auth.accessToken)" }

# 3. Direct module call (no AI)
TryStep "POST /api/study/session (direct, no AI)" {
    $session = Invoke-RestMethod -Method POST -Uri "$base/api/study/session" `
        -Headers $headers -ContentType 'application/json' `
        -Body (J @{ subject = '.NET Core'; topic = 'EF Migrations'; durationMinutes = 45; focusScore = 8 })
    $session | Format-List
}

# 4. AI assistant tests
function AiTest([string]$label, [string]$message) {
    if ($script:skipAi) {
        Step $label
        Write-Host "SKIPPED - no AI provider available." -ForegroundColor Yellow
        return
    }
    TryStep $label {
        $r = Invoke-RestMethod -Method POST -Uri "$base/api/assistant/chat" `
            -Headers $headers -ContentType 'application/json' `
            -Body (J @{ message = $message })
        Write-Host "Intent : $($r.intent)"
        Write-Host "Saved  : $($r.saved)"
        Write-Host "Reply  : $($r.reply)"
        Write-Host "By     : $($r.provider) / $($r.model)"
        if ($r.entity) { $r.entity | Format-List }
    }
}

AiTest "AI: 'I ran 5 km in 30 min'" 'I ran 5 km in 30 min, burned 380 calories'
AiTest "AI: 'I studied OOPs for 90 minutes, focus 8'" 'I studied OOPs for 90 minutes, focus 8'
AiTest "AI: 'Remind me to drink water in 30 minutes'" 'Remind me to drink water in 30 minutes'
AiTest "AI: 'I completed the water reminder' (expect follow-up question)" 'I completed the water reminder'

# 4b. Notification endpoints
TryStep "GET /api/notification" {
    $notifs = Invoke-RestMethod -Method GET -Uri "$base/api/notification" -Headers $headers
    Write-Host "Notifications stored: $($notifs.Count)"
}

TryStep "GET /api/notification/unread-count" {
    $u = Invoke-RestMethod -Method GET -Uri "$base/api/notification/unread-count" -Headers $headers
    Write-Host "Unread count: $($u.count)"
}

TryStep "POST /api/notification/device-token (register fake token)" {
    $body = @{ token = "smoke-fake-$(Get-Random)"; platform = 'windows'; deviceName = 'smoke-test' }
    Invoke-RestMethod -Method POST -Uri "$base/api/notification/device-token" `
        -Headers $headers -ContentType 'application/json' -Body (J $body) | Out-Null
    Write-Host "Token registered."
}

# 4c. Conversation history (every Chat call above persisted user+assistant turns)
TryStep "GET /api/assistant/history" {
    $h = Invoke-RestMethod -Method GET -Uri "$base/api/assistant/history" -Headers $headers
    Write-Host "History rows: $($h.Count)"
    if ($h.Count -gt 0) {
        Write-Host "First 4 turns:"
        $h | Select-Object -First 4 | ForEach-Object {
            $snippet = $_.content
            if ($snippet.Length -gt 80) { $snippet = $snippet.Substring(0,80) + '...' }
            $intentTxt = if ($_.intent) { $_.intent } else { '-' }
            Write-Host ("  [{0,9}] intent={1,-18} {2}" -f $_.role, $intentTxt, $snippet)
        }
    }
}

# 4d. Cache hit verification: same idempotent (query) message twice.
#     First call populates cache; second should return identical reply much faster.
AiTest "AI cache-warmup: 'how am I doing this week?'" 'how am I doing this week?'
$sw = [System.Diagnostics.Stopwatch]::StartNew()
AiTest "AI cache-replay: 'how am I doing this week?' (expect cache hit)" 'how am I doing this week?'
$sw.Stop()
Write-Host ("  Cache-replay round-trip: {0} ms (cache hit if << first call)" -f $sw.ElapsedMilliseconds)

# 5. Dashboard composite read
TryStep "GET /api/dashboard" {
    $dash = Invoke-RestMethod -Method GET -Uri "$base/api/dashboard" -Headers $headers
    Write-Host "Productivity score: $($dash.productivityScore)"
    Write-Host "Study today: $($dash.study.todayMinutes) min"
    Write-Host "Run today  : $($dash.run.todayKm) km"
    Write-Host "AI insights: $($dash.aiRecommendations.Count)"
}

Write-Host ""
if ($script:failures.Count -eq 0) {
    Write-Host "=== All checks passed ===" -ForegroundColor Green
    exit 0
} else {
    Write-Host "=== $($script:failures.Count) check(s) failed ===" -ForegroundColor Red
    foreach ($f in $script:failures) {
        Write-Host ("  - " + $f) -ForegroundColor Red
    }
    exit 1
}
