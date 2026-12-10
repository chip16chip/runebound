FROM python:3.13-slim
WORKDIR /app
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
COPY requirements/backend.in /app/requirements.txt
RUN pip install --no-cache-dir -r /app/requirements.txt && useradd --uid 10001 --create-home runebound
COPY backend /app/backend
USER runebound
EXPOSE 8000
# Day 4: cloud hosts (Render) set PORT at runtime; local Compose keeps 8000.
CMD ["sh", "-c", "exec uvicorn backend.main:app --host 0.0.0.0 --port ${PORT:-8000} --workers 1 --ws-max-size 65536 --ws-max-queue 32 --ws-ping-interval 5 --ws-ping-timeout 5"]
