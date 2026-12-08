param([string]$BaseUrl = 'http://127.0.0.1:5082')

# Writes test decisions: run only against an isolated, disposable database.
$ErrorActionPreference = 'Stop'

function Send-Json([string]$Method, [string]$Path, $Body) {
    $json = ConvertTo-Json -InputObject $Body -Depth 20
    Invoke-WebRequest -UseBasicParsing -Method $Method -Uri "$BaseUrl$Path" `
        -ContentType 'application/json' -Body ([Text.Encoding]::UTF8.GetBytes($json))
}

function Expect-Status([int]$Expected, [scriptblock]$Action) {
    try {
        $response = & $Action
        $actual = [int]$response.StatusCode
    } catch {
        if (-not $_.Exception.Response) { throw }
        $actual = [int]$_.Exception.Response.StatusCode
    }
    if ($actual -ne $Expected) { throw "Expected HTTP $Expected, got $actual" }
}

$catalog = Invoke-RestMethod "$BaseUrl/api/integration-stubs/catalog"
if ($catalog.mode -ne 'stub') { throw 'Integration stub mode is not enabled.' }
$internships = Invoke-RestMethod "$BaseUrl/api/internships"
$current = @($internships.modules | ForEach-Object { $_.internships }) |
    Where-Object { $_.status -eq 'inProgress' } | Select-Object -First 1
if (-not $current) { throw 'An isolated seeded demo database is required.' }
$participant = $catalog.participants | Where-Object { $_.id -eq $current.participantId }
$practice = $catalog.practices | Where-Object { $_.id -eq $participant.practiceId }
$practice.stages = @($practice.stages | Where-Object { -not $_.isArchived })
foreach ($stage in $practice.stages) {
    $stage.course = 3
    $stage.semester = 6
}
$planPath = "/api/integration-stubs/academic/practices/$($practice.id)/plan"
$plan = @{ startDate = $practice.startDate; endDate = $practice.endDate; hours = $practice.hours; stages = $practice.stages }
Expect-Status 204 { Send-Json 'PUT' $planPath $plan }
$plan.hours = -1
Expect-Status 400 { Send-Json 'PUT' $planPath $plan }
$plan.hours = $practice.hours
$plan.stages[0].id = [Guid]::Empty.ToString()
Expect-Status 400 { Send-Json 'PUT' $planPath $plan }

$detail = Invoke-RestMethod "$BaseUrl/api/internships/$($participant.id)"
$stages = @($detail.stages | Sort-Object order)
$progressPath = "/api/integration-stubs/teacher/participants/$($participant.id)/progress"
$progress = @{
    status = 'inProgress'
    currentStageId = $stages[0].id
    stages = @($stages | ForEach-Object {
        @{stageId = $_.id; status = $(if ($_.id -eq $stages[0].id) {'inProgress'} else {'notStarted'}); completedHours = 0}
    })
}
Expect-Status 204 { Send-Json 'PUT' $progressPath $progress }
$updated = Invoke-RestMethod "$BaseUrl/api/internships/$($participant.id)"
if ($updated.currentStage.id -ne $stages[0].id -or $updated.completedHours -ne 0) {
    throw 'Teacher progress was not reflected in student API.'
}
$progress.stages[0].completedHours = [int]$stages[0].plannedHours + 1
Expect-Status 400 { Send-Json 'PUT' $progressPath $progress }

$documents = Invoke-RestMethod "$BaseUrl/api/documents?participantId=$($participant.id)"
$submitted = $documents | Where-Object { $_.status -eq 'submitted' } | Select-Object -First 1
if (-not $submitted) { throw 'No submitted demo document available.' }
$reviewPath = "/api/integration-stubs/teacher/documents/$($submitted.id)/review"
$review = @{versionNumber = 999999; decision = 'return'; authorName = 'Integration Test'; comment = 'Test feedback'}
Expect-Status 409 { Send-Json 'POST' $reviewPath $review }
$review.versionNumber = $submitted.currentVersionNumber
$review.comment = ''
Expect-Status 400 { Send-Json 'POST' $reviewPath $review }
$review.comment = 'Test feedback'
Expect-Status 204 { Send-Json 'POST' $reviewPath $review }
$document = Invoke-RestMethod "$BaseUrl/api/documents/$($submitted.id)"
if ($document.status -ne 'returned' -or -not ($document.comments | Where-Object fullText -eq 'Test feedback')) {
    throw 'Review was not persisted or exposed to the student.'
}
Expect-Status 409 { Send-Json 'POST' $reviewPath $review }
$missing = [Guid]::NewGuid()
Expect-Status 404 { Send-Json 'POST' "/api/integration-stubs/teacher/documents/$missing/review" $review }
Write-Output 'PASS: plan validation, teacher progress, stale-version guard, review persistence, duplicate rejection, missing document.'
