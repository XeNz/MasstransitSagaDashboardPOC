#!/bin/bash

# Start MassTransit Dashboard with PostgreSQL

echo "Starting MassTransit Dashboard..."
echo ""

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Docker is not running. Please start Docker first."
    exit 1
fi

echo "Starting PostgreSQL container..."
docker-compose up -d

echo "Waiting for PostgreSQL to be ready..."
sleep 3

# Check if PostgreSQL is ready
until docker-compose exec -T postgres pg_isready -U dashboard_user -d masstransit_dashboard > /dev/null 2>&1; do
    echo "   Waiting for PostgreSQL..."
    sleep 1
done

echo "✅ PostgreSQL is ready!"
echo ""
