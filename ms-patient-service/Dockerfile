# =========================
# Stage 1 : Build (dépendances)
# =========================
FROM python:3.14-slim AS build
WORKDIR /app

COPY requirements.txt .
RUN python -m venv /opt/venv && /opt/venv/bin/pip install --no-cache-dir -r requirements.txt

# =========================
# Stage 2 : Runtime
# =========================
FROM python:3.14-slim
WORKDIR /app

COPY --from=build /opt/venv /opt/venv
COPY app app

EXPOSE 8083

ENTRYPOINT ["/opt/venv/bin/python", "-m", "app"]
