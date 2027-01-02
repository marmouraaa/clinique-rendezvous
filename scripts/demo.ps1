# Scenario complet a travers la passerelle (http://localhost:8080).
# Usage : powershell -ExecutionPolicy Bypass -File scripts\demo.ps1
param([string]$Gateway = 'http://localhost:8080')

$script:echecs = 0

function Appel($titre, $methode, $chemin, $corps, $attendu) {
    $p = @{ Uri = "$Gateway$chemin"; Method = $methode; UseBasicParsing = $true; TimeoutSec = 20 }
    if ($corps) {
        $p.Body = [Text.Encoding]::UTF8.GetBytes(($corps | ConvertTo-Json))
        $p.ContentType = 'application/json'
    }
    try {
        $r = Invoke-WebRequest @p
        $code = [int]$r.StatusCode
        $texte = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
    } catch {
        if (-not $_.Exception.Response) { throw }
        $code = [int]$_.Exception.Response.StatusCode
        $flux = $_.Exception.Response.GetResponseStream(); $flux.Position = 0
        $texte = (New-Object IO.StreamReader($flux, [Text.Encoding]::UTF8)).ReadToEnd()
    }
    $ok = $code -eq $attendu
    if (-not $ok) { $script:echecs++ }
    $couleur = if ($ok) { 'Green' } else { 'Red' }
    Write-Host ("`n{0}`n  {1} {2} -> {3} (attendu {4})" -f $titre, $methode, $chemin, $code, $attendu) -ForegroundColor $couleur
    if ($texte) { Write-Host "  $texte" }
    if ($texte) { return ($texte | ConvertFrom-Json) }
}

# Apres un demarrage, Eureka met quelques secondes a diffuser les adresses.
Write-Host 'Attente des services...'
foreach ($chemin in '/medecins', '/patients', '/rendezvous?patientId=1') {
    $pret = $false
    for ($i = 0; $i -lt 40 -and -not $pret; $i++) {
        try { Invoke-WebRequest "$Gateway$chemin" -UseBasicParsing -TimeoutSec 15 | Out-Null; $pret = $true }
        catch { Start-Sleep -Seconds 3 }
    }
    if (-not $pret) { Write-Host "$chemin ne repond pas : voir 'docker compose ps' et 'docker compose logs'" -ForegroundColor Red; exit 1 }
}

$suffixe = Get-Date -Format 'yyyyMMddHHmmss'
$medecin = Appel '1. Ajouter un medecin (ms-medecin)' POST '/medecins' @{ nom = 'Trabelsi'; prenom = 'Leila'; specialite = 'Cardiologie' } 201
$m = $medecin.id
$c1 = (Appel '2. Ajouter un premier creneau' POST "/medecins/$m/creneaux" @{ debut = '2027-02-01T09:00:00'; fin = '2027-02-01T09:30:00' } 201).id
$c2 = (Appel '   ... et un second' POST "/medecins/$m/creneaux" @{ debut = '2027-02-01T10:00:00'; fin = '2027-02-01T10:30:00' } 201).id
$p = (Appel '3. Ajouter un patient (ms-patient)' POST '/patients' @{ nom = 'Ben Ali'; prenom = 'Sami'; email = "sami.$suffixe@example.com"; dateNaissance = '1990-04-02' } 201).id

$demande = @{ patientId = $p; medecinId = $m; creneauId = $c1 }
$r = (Appel '4. Reserver (ms-rendezvous appelle medecin puis patient)' POST '/rendezvous' $demande 201).id
Appel '5. Reserver le meme creneau : refuse' POST '/rendezvous' $demande 409 | Out-Null
Appel '6. Patient inconnu : refuse' POST '/rendezvous' @{ patientId = 999999; medecinId = $m; creneauId = $c2 } 404 | Out-Null
Appel '7. Le creneau est marque occupe chez le medecin' GET "/medecins/$m/creneaux" $null 200 | Out-Null
Appel '8. Deplacer le rendez-vous sur le second creneau' PUT "/rendezvous/$r" @{ creneauId = $c2 } 200 | Out-Null
Appel '9. Annuler' DELETE "/rendezvous/$r" $null 204 | Out-Null
Appel '10. Annuler une deuxieme fois : refuse' DELETE "/rendezvous/$r" $null 409 | Out-Null
Appel '11. Les deux creneaux sont de nouveau libres' GET "/medecins/$m/creneaux" $null 200 | Out-Null

# Kafka est asynchrone : les notifications arrivent un peu apres la reponse HTTP.
for ($i = 0; $i -lt 15; $i++) {
    $n = @(Invoke-RestMethod "$Gateway/patients/$p/notifications")[0]
    if (@($n).Count -ge 4) { break }
    Start-Sleep -Seconds 1
}
$n = Appel '12. Notifications recues par Kafka (4 attendues)' GET "/patients/$p/notifications" $null 200
if (@($n).Count -ne 4) { $script:echecs++; Write-Host "  $(@($n).Count) notification(s) au lieu de 4" -ForegroundColor Red }

if ($script:echecs) { Write-Host "`n$($script:echecs) etape(s) en echec" -ForegroundColor Red; exit 1 }
Write-Host "`nScenario complet reussi" -ForegroundColor Green