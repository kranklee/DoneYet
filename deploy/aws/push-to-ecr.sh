#!/usr/bin/env bash
# Builds the API image for x86_64 and pushes it to ECR as doneyet-api:latest.
# Run from the repository root:  AWS_REGION=us-east-1 ./deploy/aws/push-to-ecr.sh
# Needs: AWS CLI v2 signed in (aws configure / aws sso login) and Docker running.
set -euo pipefail

REGION="${AWS_REGION:-us-east-1}"
REPO="doneyet-api"
ACCOUNT_ID="$(aws sts get-caller-identity --query Account --output text)"
REGISTRY="${ACCOUNT_ID}.dkr.ecr.${REGION}.amazonaws.com"

echo "Account ${ACCOUNT_ID}, region ${REGION}"

if ! aws ecr describe-repositories --repository-names "${REPO}" --region "${REGION}" >/dev/null 2>&1; then
  echo "Creating ECR repository ${REPO}"
  aws ecr create-repository --repository-name "${REPO}" --region "${REGION}" >/dev/null
fi

aws ecr get-login-password --region "${REGION}" | docker login --username AWS --password-stdin "${REGISTRY}"

docker build --platform linux/amd64 -t "${REPO}:latest" src/DoneYet.Api
docker tag "${REPO}:latest" "${REGISTRY}/${REPO}:latest"
docker push "${REGISTRY}/${REPO}:latest"

echo
echo "Pushed ${REGISTRY}/${REPO}:latest"
echo "Put that image URI into deploy/aws/task-definition.json."
