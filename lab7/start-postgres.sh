#!/bin/bash
set -eu

pg_isready="$(brew --prefix postgresql@17)/bin/pg_isready"
if [[ ! -x "$pg_isready" ]]; then
    echo 'Установите PostgreSQL: brew install postgresql@17' >&2
    exit 1
fi

ready() {
    "$pg_isready" -q -h 127.0.0.1 -p 5432 -U lab7 -d lab7 -t 1
}

if ! ready; then
    brew services run postgresql@17
    SECONDS=0
    until ready; do
        if (( SECONDS >= 30 )); then
            echo 'PostgreSQL не готов. Проверьте состояние: brew services info postgresql@17' >&2
            exit 1
        fi
        sleep 1
    done
fi

echo 'PostgreSQL принимает подключения на 127.0.0.1:5432.'
