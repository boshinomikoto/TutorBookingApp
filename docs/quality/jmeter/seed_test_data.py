#!/usr/bin/env python3
"""
Насеивает тестовую SQLite-базу TutorBookingApp данными для нефункциональной
перевірки (ЛР9, п. 9.5.3). Схема должна уже существовать в файле (создаётся
автоматическим Database.MigrateAsync() при первом запуске сервера).

Usage: python3 seed_test_data.py <path-to-db> [student_count] [consultation_count]
"""
import random
import sqlite3
import sys
from datetime import datetime, timedelta

def main():
    if len(sys.argv) < 2:
        print("Usage: python3 seed_test_data.py <path-to-db> [student_count] [consultation_count]")
        sys.exit(1)

    db_path = sys.argv[1]
    student_count = int(sys.argv[2]) if len(sys.argv) > 2 else 50
    consultation_count = int(sys.argv[3]) if len(sys.argv) > 3 else 1000

    conn = sqlite3.connect(db_path)
    cur = conn.cursor()

    # Перевіряємо, що схема вже створена (міграціями сервера).
    cur.execute("SELECT name FROM sqlite_master WHERE type='table' AND name='Consultations'")
    if cur.fetchone() is None:
        print("Таблиця Consultations не знайдена. Спочатку запусти сервер один раз "
              "з цим файлом бази, щоб застосувались міграції.")
        sys.exit(1)

    first_names = ["Іван", "Марія", "Олег", "Катерина", "Андрій", "Наталія",
                   "Сергій", "Юлія", "Дмитро", "Оксана", "Максим", "Вікторія"]
    last_names = ["Петренко", "Коваленко", "Шевченко", "Бондаренко", "Ткаченко",
                  "Кравченко", "Олійник", "Мороз", "Руденко", "Мельник"]
    statuses = ["Scheduled", "Completed", "Cancelled"]
    topics = ["Похідні та інтеграли", "Лінійна алгебра", "Теорія ймовірностей",
              "Комбінаторика", "Диференціальні рівняння", None]

    # Студенти
    student_ids = []
    for _ in range(student_count):
        full_name = f"{random.choice(first_names)} {random.choice(last_names)}"
        phone = f"+380{random.randint(500000000, 999999999)}"
        cur.execute(
            "INSERT INTO Students (FullName, Phone, Notes) VALUES (?, ?, NULL)",
            (full_name, phone),
        )
        student_ids.append(cur.lastrowid)

    # Консультації, розкидані по датах +- 90 днів від сьогодні
    base = datetime.utcnow()
    for _ in range(consultation_count):
        student_id = random.choice(student_ids)
        offset_days = random.randint(-90, 90)
        offset_minutes = random.randint(0, 23 * 60)
        start = base + timedelta(days=offset_days, minutes=offset_minutes)
        duration = random.choice([30, 60, 90])
        status = random.choices(statuses, weights=[0.2, 0.7, 0.1])[0]
        topic = random.choice(topics) if status != "Scheduled" else None
        cur.execute(
            "INSERT INTO Consultations (StudentId, StartDateTime, DurationMinutes, Status, Topic, Notes) "
            "VALUES (?, ?, ?, ?, ?, NULL)",
            (student_id, start.strftime("%Y-%m-%d %H:%M:%S"), duration, status, topic),
        )

    conn.commit()

    cur.execute("SELECT COUNT(*) FROM Students")
    s_count = cur.fetchone()[0]
    cur.execute("SELECT COUNT(*) FROM Consultations")
    c_count = cur.fetchone()[0]
    conn.close()

    print(f"Готово: {s_count} студентів, {c_count} консультацій у {db_path}")

if __name__ == "__main__":
    main()
