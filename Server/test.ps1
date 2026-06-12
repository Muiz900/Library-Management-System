
$auth = New-WebServiceProxy -Uri "http://localhost:53251/Service%20Files/AuthService.svc?wsdl"
$types = $auth.GetType().Assembly.GetTypes()
$reqType = $types | Where-Object { $_.Name -eq "RegisterRequest" } | Select-Object -First 1
$req = [Activator]::CreateInstance($reqType)
$req.FirstName = "Test"
$req.LastName = "User"
$req.Email = "test1@example.com"
$req.Password = "Test1234!"

try {
    $res = $auth.Register($req)
    Write-Host "Register PASS: $($res.Success) - $($res.Message)"
} catch {
    Write-Host "Register FAIL: $_"
}

$loginReqType = $types | Where-Object { $_.Name -eq "LoginRequest" } | Select-Object -First 1
$loginReq = [Activator]::CreateInstance($loginReqType)
$loginReq.Email = "test1@example.com"
$loginReq.Password = "Test1234!"

try {
    $res = $auth.Login($loginReq)
    Write-Host "Login PASS: $($res.Success) - $($res.Message) - Token: $($res.Token)"
} catch {
    Write-Host "Login FAIL: $_"
}

