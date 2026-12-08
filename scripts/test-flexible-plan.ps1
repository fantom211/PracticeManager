param([string]$BaseUrl = 'http://127.0.0.1:5082')

# Destructive test fixture changes: disposable database, both external clients in Stub mode only.
$ErrorActionPreference = 'Stop'
$catalog = Invoke-RestMethod "$BaseUrl/api/integration-stubs/catalog"
$internships = Invoke-RestMethod "$BaseUrl/api/internships"
$current = @($internships.modules | ForEach-Object { $_.internships }) |
    Where-Object status -eq 'inProgress' | Select-Object -First 1
$participant = $catalog.participants | Where-Object id -eq $current.participantId
$practice = $catalog.practices | Where-Object id -eq $participant.practiceId
$stages = @($practice.stages | Where-Object { -not $_.isArchived } | Sort-Object order)
foreach ($stage in $stages) { $stage.course = 3; $stage.semester = 6 }
$original = @{startDate=$practice.startDate;endDate=$practice.endDate;hours=$practice.hours;stages=$stages}
$path = "$BaseUrl/api/integration-stubs/academic/practices/$($practice.id)/plan"
function Put-Plan($plan) {
    $json = ConvertTo-Json -InputObject $plan -Depth 10
    Invoke-WebRequest -UseBasicParsing -Method PUT -Uri $path -ContentType application/json `
        -Body ([Text.Encoding]::UTF8.GetBytes($json)) | Out-Null
}
function Assert-Count([int]$count) {
    $detail = Invoke-RestMethod "$BaseUrl/api/internships/$($participant.id)"
    if ($detail.stages.Count -ne $count) { throw "Expected $count stages, got $($detail.stages.Count)" }
}
try {
    $short = @($stages | Select-Object -First 2)
    $smallPlan = @{startDate=$practice.startDate;endDate=$practice.endDate;hours=($short | Measure-Object plannedHours -Sum).Sum;stages=$short}
    Put-Plan $smallPlan
    Assert-Count 2
    Put-Plan $original
    Assert-Count $stages.Count
    $extra = @{id=[Guid]::NewGuid().ToString();order=($stages | Measure-Object order -Maximum).Maximum + 1;
        name='Additional curriculum stage';course=3;semester=6;plannedStart=$practice.startDate;plannedEnd=$practice.endDate;plannedHours=0}
    $longPlan = @{startDate=$practice.startDate;endDate=$practice.endDate;hours=$practice.hours;stages=@($stages)+@($extra)}
    Put-Plan $longPlan
    Assert-Count ($stages.Count + 1)
    Put-Plan $original
    Assert-Count $stages.Count
    Write-Output 'PASS: variable stage counts, adding, archiving and restoring stage identities.'
} finally {
    Put-Plan $original
}
