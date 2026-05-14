# Быстрый старт

## Запуск системы

1. Убедитесь, что Docker и Docker Compose установлены и запущены.

2. Откройте терминал в корневой директории проекта.

3. Выполните команду:
   ```bash
   docker compose up --build
   ```

4. Дождитесь запуска всех сервисов. Вы увидите сообщения о том, что сервисы готовы к работе.

## Проверка работы системы

### Через Swagger UI

Откройте в браузере:
- API Gateway: http://localhost:5000/swagger
- File Storing Service: http://localhost:5001/swagger
- File Analysis Service: http://localhost:5002/swagger

### Через Postman

Импортируйте файл `postman_collection.json` в Postman и используйте готовые запросы.

## Примеры использования

### 1. Отправка работы на проверку

```bash
curl -X POST "http://localhost:5000/api/Works/submit" \
  -F "StudentName=Иван Иванов" \
  -F "AssignmentId=assignment-1" \
  -F "file=@work.txt"
```

Ответ будет содержать информацию о загруженной работе, включая `Id`, который понадобится для дальнейших запросов.

### 2. Получение отчетов по работе

```bash
curl "http://localhost:5000/api/Works/{workId}/reports"
```

Замените `{workId}` на ID работы, полученный при загрузке.

### 3. Получение облака слов

```bash
curl "http://localhost:5000/api/Works/{workId}/wordcloud"
```

Ответ будет содержать URL изображения облака слов.

## Тестирование плагиата

Для тестирования функции определения плагиата:

1. Загрузите первую работу:
   ```bash
   curl -X POST "http://localhost:5000/api/Works/submit" \
     -F "StudentName=Студент 1" \
     -F "AssignmentId=test-assignment" \
     -F "file=@work1.txt"
   ```

2. Подождите несколько секунд для завершения анализа.

3. Загрузите вторую работу с похожим содержимым:
   ```bash
   curl -X POST "http://localhost:5000/api/Works/submit" \
     -F "StudentName=Студент 2" \
     -F "AssignmentId=test-assignment" \
     -F "file=@work2.txt"
   ```

4. Получите отчеты по второй работе - должен быть обнаружен плагиат.

## Остановка системы

Нажмите `Ctrl+C` в терминале или выполните:
```bash
docker compose down
```

Для полной очистки данных:
```bash
docker compose down -v
```

