# Builds the API image for x86_64 and pushes it to ECR as doneyet-api:latest.
# Run from the repository root in PowerShell:  .\deploy\aws\push-to-ecr.ps1 -Region us-east-1
# Needs: AWS CLI v2 signed in (aws configure / aws sso login) and Docker Desktop running.
param([string]$Region = "us-east-1")
$ErrorActionPreference = "Stop"

$Repo = "doneyet-api"
$AccountId = (aws sts get-caller-identity --query Account --output text).Trim()
$Registry = "$AccountId.dkr.ecr.$Region.amazonaws.com"
Write-Host "Account $AccountId, region $Region"

aws ecr describe-repositories --repository-names $Repo --region $Region *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Creating ECR repository $Repo"
    aws ecr create-repository --repository-name $Repo --region $Region | Out-Null
}

aws ecr get-login-password --region $Region | docker login --username AWS --password-stdin $Registry
if ($LASTEXITCODE -ne 0) { throw "docker login failed" }

docker build --platform linux/amd64 -t "${Repo}:latest" src/DoneYet.Api
if ($LASTEXITCODE -ne 0) { throw "docker build failed" }
docker tag "${Repo}:latest" "$Registry/${Repo}:latest"
docker push "$Registry/${Repo}:latest"
if ($LASTEXITCODE -ne 0) { throw "docker push failed" }

Write-Host ""
Write-Host "Pushed $Registry/${Repo}:latest"
Write-Host "Put that image URI into deploy/aws/task-definition.json."
