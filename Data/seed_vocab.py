import pyodbc
import random
import uuid
from faker import Faker
from datetime import datetime, timedelta
import json

# ==========================================
# 1. CẤU HÌNH KẾT NỐI
# ==========================================
# Driver và Server theo cấu hình của bạn
SERVER = "HEDI-SNOWY\\SQLEXPRESS"
DATABASE = "VocabularyDB"  # Đã chỉnh lại theo schema bảng bạn gửi
DRIVER = "{ODBC Driver 17 for SQL Server}"

connection_string = (
    f"DRIVER={DRIVER};"
    f"SERVER={SERVER};"
    f"DATABASE={DATABASE};"
    f"Trusted_Connection=yes;"
)

# Hash mật khẩu cố định theo yêu cầu (Admin123! hoặc tương tự)
# Tất cả user được tạo sẽ dùng chung mật khẩu này
FIXED_PASSWORD_HASH = "AQAAAAIAAYagAAAAEG5+YMfs92Jm/0ezQ6lJ3grr0xW96KLMS+NsN6zNQE6JXutFcI//9mPzMjdQyKti6Q=="

fake = Faker()

# ==========================================
# 2. DỮ LIỆU TỪ VỰNG "THẬT" (THEO CHỦ ĐỀ)
# ==========================================
VOCAB_DATA = {
    "Animals & Nature": [
        ("Amphibian", "A cold-blooded vertebrate animal of a class that comprises the frogs, toads, newts, and salamanders."),
        ("Photosynthesis", "The process by which green plants use sunlight to synthesize foods from carbon dioxide and water."),
        ("Biodiversity", "The variety of life in the world or in a particular habitat or ecosystem."),
        ("Habitat", "The natural home or environment of an animal, plant, or other organism."),
        ("Predator", "An animal that naturally preys on others."),
        ("Ecosystem", "A biological community of interacting organisms and their physical environment."),
        ("Nocturnal", "Done, occurring, or active at night."),
        ("Migration", "Seasonal movement of animals from one region to another."),
        ("Conservation", "Preservation, protection, or restoration of the natural environment."),
        ("Extinction", "The state or process of a species, family, or larger group being or becoming extinct.")
    ],
    "Technology & Science": [
        ("Algorithm", "A process or set of rules to be followed in calculations or other problem-solving operations."),
        ("Bandwidth", "The range of frequencies used for a particular signal."),
        ("Encryption", "The process of converting information or data into a code, especially to prevent unauthorized access."),
        ("Artificial Intelligence", "The theory and development of computer systems able to perform tasks that normally require human intelligence."),
        ("Database", "A structured set of data held in a computer, especially one that is accessible in various ways."),
        ("Software", "The programs and other operating information used by a computer."),
        ("Hardware", "The machines, wiring, and other physical components of a computer or other electronic system."),
        ("Network", "A group or system of interconnected people or things."),
        ("Server", "A computer or computer program that manages access to a centralized resource or service in a network."),
        ("Cloud Computing", "The practice of using a network of remote servers hosted on the Internet to store, manage, and process data.")
    ],
    "Academic Verbs": [
        ("Analyze", "Examine methodically and in detail the constitution or structure of something."),
        ("Evaluate", "Form an idea of the amount, number, or value of; assess."),
        ("Interpret", "Explain the meaning of (information, words, or actions)."),
        ("Hypothesize", "Put something forward as a hypothesis."),
        ("Synthesize", "Combine (a number of things) into a coherent whole."),
        ("Demonstrate", "Clearly show the existence or truth of (something) by giving proof or evidence."),
        ("Justify", "Show or prove to be right or reasonable."),
        ("Illustrate", "Provide with pictures or explain something with examples."),
        ("Contrast", "The state of being strikingly different from something else."),
        ("Summarize", "Give a brief statement of the main points of (something).")
    ]
}

# ==========================================
# 3. CÁC HÀM HỖ TRỢ
# ==========================================

def get_role_id(cursor, role_name):
    # Tìm RoleId dựa trên NormalizedName để chính xác
    cursor.execute("SELECT Id FROM AspNetRoles WHERE NormalizedName = ?", role_name.upper())
    row = cursor.fetchone()
    if row:
        return row[0]
    return None

def create_user(cursor, role_id, full_name, class_id=None):
    user_id = str(uuid.uuid4())
    email = fake.unique.email()
    normalized_email = email.upper()
    username = email
    normalized_username = email.upper()
    
    # Tạo user với PasswordHash cố định
    sql = """
    INSERT INTO AspNetUsers (
        Id, UserName, NormalizedUserName, Email, NormalizedEmail, 
        EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, 
        PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, 
        AccessFailedCount, FullName, ClassId, ForcePasswordChange, IsDeleted
    ) VALUES (?, ?, ?, ?, ?, 1, ?, ?, ?, 0, 0, 1, 0, ?, ?, 0, 0)
    """
    
    cursor.execute(sql, (
        user_id, username, normalized_username, email, normalized_email, 
        FIXED_PASSWORD_HASH, str(uuid.uuid4()), str(uuid.uuid4()), 
        full_name, class_id
    ))
    
    # Gán Role cho user
    cursor.execute("INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (?, ?)", (user_id, role_id))
    
    return user_id, email

# ==========================================
# 4. LOGIC CHÍNH
# ==========================================

def main():
    conn = None
    try:
        print(f"🔌 Connecting to {SERVER} - {DATABASE}...")
        conn = pyodbc.connect(connection_string)
        cursor = conn.cursor()
        print("✅ Connected successfully.")

        # 1. Lấy ID của các Role
        # Giả định role đã được seed bằng code C# (Admin, Teacher, Student)
        admin_role_id = get_role_id(cursor, "Admin")
        teacher_role_id = get_role_id(cursor, "Teacher")
        student_role_id = get_role_id(cursor, "Student")

        if not teacher_role_id or not student_role_id:
            print("❌ Error: Roles (Teacher/Student) not found in DB. Please run the ASP.NET app once to seed roles.")
            return

        # 2. Tạo TEACHERS (5 người)
        print("👤 Seeding Teachers...")
        teachers = []
        for _ in range(5):
            t_id, t_email = create_user(cursor, teacher_role_id, fake.name())
            teachers.append(t_id)
        print(f"   -> Created {len(teachers)} teachers.")

        # 3. Tạo CLASSES (10 lớp) và gán cho Teacher
        print("🏫 Seeding Classes...")
        classes = []
        for i in range(10):
            teacher_id = random.choice(teachers)
            # Tạo tên lớp kiểu "Class 10A - English"
            grade = random.choice(['10', '11', '12'])
            section = random.choice(['A', 'B', 'C', 'D'])
            subject = random.choice(['Basic', 'Advanced', 'IELTS', 'Comm.'])
            class_name = f"Class {grade}{section} - {subject}"
            desc = fake.sentence(nb_words=6)
            
            cursor.execute("""
                INSERT INTO Classes (ClassName, Description, TeacherId, IsDeleted) 
                OUTPUT INSERTED.Id 
                VALUES (?, ?, ?, 0)
            """, (class_name, desc, teacher_id))
            class_id = cursor.fetchone()[0]
            classes.append(class_id)
        print(f"   -> Created {len(classes)} classes.")

        # 4. Tạo STUDENTS (50 học sinh) và gán vào Class
        print("🎓 Seeding Students...")
        students = []
        for _ in range(50):
            # 90% học sinh có lớp, 10% chưa có lớp (Unassigned)
            class_id = random.choice(classes) if random.random() > 0.1 else None
            
            s_id, s_email = create_user(cursor, student_role_id, fake.name(), class_id)
            students.append({'id': s_id, 'class_id': class_id})
        print(f"   -> Created {len(students)} students.")

        # 5. Tạo STUDY SETS và FLASHCARDS (Dữ liệu thật)
        print("📚 Seeding Study Sets & Flashcards...")
        study_sets = []
        
        for t_id in teachers:
            # Mỗi giáo viên tạo 2-3 bộ
            num_sets = random.randint(2, 3)
            for _ in range(num_sets):
                # Chọn ngẫu nhiên topic từ từ điển thật
                topic_name = random.choice(list(VOCAB_DATA.keys()))
                title = f"{topic_name}: {fake.catch_phrase()}"
                
                cursor.execute("""
                    INSERT INTO StudySets (Title, CreatorId, IsDeleted)
                    OUTPUT INSERTED.Id
                    VALUES (?, ?, 0)
                """, (title, t_id))
                set_id = cursor.fetchone()[0]
                
                # Thêm Flashcards cho bộ này
                cards_data = VOCAB_DATA[topic_name]
                # Lấy ngẫu nhiên 6-10 thẻ để mỗi bộ có độ dài khác nhau
                selected_cards = random.sample(cards_data, k=random.randint(6, len(cards_data)))
                
                flashcard_ids = []
                for term, definition in selected_cards:
                    cursor.execute("""
                        INSERT INTO Flashcards (Term, Definition, StudySetId, IsDeleted)
                        OUTPUT INSERTED.Id
                        VALUES (?, ?, ?, 0)
                    """, (term, definition, set_id))
                    flashcard_ids.append(cursor.fetchone()[0])
                
                study_sets.append({'id': set_id, 'card_ids': flashcard_ids, 'topic': topic_name})
        
        print(f"   -> Created {len(study_sets)} study sets.")

        # 6. GÁN STUDY SETS VÀO CLASS (Assignment)
        print("🔗 Assigning Sets to Classes...")
        for c_id in classes:
            # Mỗi lớp được gán 2-4 bộ đề bất kỳ
            sets_to_assign = random.sample(study_sets, k=random.randint(2, 4))
            for s in sets_to_assign:
                # Kiểm tra trùng lặp
                cursor.execute("SELECT COUNT(*) FROM ClassStudySets WHERE ClassId=? AND StudySetId=?", (c_id, s['id']))
                if cursor.fetchone()[0] == 0:
                    cursor.execute("INSERT INTO ClassStudySets (ClassId, StudySetId) VALUES (?, ?)", (c_id, s['id']))

        # 7. GIẢ LẬP HỌC TẬP (PROGRESS, MASTERY, TEST)
        print("🚀 Simulating Student Activity...")
        
        # Lấy assignments hiện tại
        cursor.execute("SELECT ClassId, StudySetId FROM ClassStudySets")
        assignments = cursor.fetchall()
        assignments_map = {} # { class_id: [set_id1, set_id2] }
        for row in assignments:
            if row[0] not in assignments_map: assignments_map[row[0]] = []
            assignments_map[row[0]].append(row[1])

        progress_count = 0
        for student in students:
            s_id = student['id']
            c_id = student['class_id']
            
            if not c_id or c_id not in assignments_map:
                continue 

            # Phân loại học sinh (Persona)
            # HighAchiever: Chăm chỉ, điểm cao
            # Average: Bình thường
            # Slacker: Lười học
            persona = random.choices(['HighAchiever', 'Average', 'Slacker'], weights=[20, 60, 20], k=1)[0]

            my_sets = assignments_map[c_id]
            
            for set_id in my_sets:
                set_info = next((s for s in study_sets if s['id'] == set_id), None)
                if not set_info: continue
                
                card_ids = set_info['card_ids']
                total_cards = len(card_ids)
                
                # Slacker: 50% khả năng bỏ qua bài này
                if persona == 'Slacker' and random.random() > 0.5:
                    # Tạo progress rỗng (0%)
                    cursor.execute("""
                        INSERT INTO StudentProgress (StudentId, StudySetId, MasteryPercentage, LastStudied)
                        VALUES (?, ?, 0, GETDATE())
                    """, (s_id, set_id))
                    continue

                mastered_count = 0
                
                # Tạo FlashcardMastery cho từng thẻ
                for f_id in card_ids:
                    # Logic trạng thái thẻ dựa trên Persona
                    if persona == 'HighAchiever':
                        state = 2 # Mastered
                        streak = random.randint(2, 5)
                        missed = 0
                        wrong = 0
                    elif persona == 'Average':
                        # Random: 40% Mastered, 40% Learning, 20% New
                        r = random.random()
                        if r < 0.4: state = 2
                        elif r < 0.8: state = 1
                        else: state = 0
                        
                        streak = 2 if state == 2 else random.randint(0, 1)
                        missed = random.randint(0, 3)
                        wrong = random.randint(0, 2)
                    else: # Slacker (nếu có học)
                        state = 1 if random.random() > 0.7 else 0
                        streak = 0
                        missed = random.randint(2, 5)
                        wrong = random.randint(1, 3)

                    if state == 2: mastered_count += 1

                    cursor.execute("""
                        INSERT INTO FlashcardMastery (StudentId, FlashcardId, MasteryState, CorrectStreak, MissedCount, WrongCount, LastReviewed)
                        VALUES (?, ?, ?, ?, ?, ?, DATEADD(day, -?, GETDATE()))
                    """, (s_id, f_id, state, streak, missed, wrong, random.randint(0, 5)))

                # Tính Mastery %
                mastery_pct = round((mastered_count / total_cards) * 100, 1) if total_cards > 0 else 0
                
                # Tạo Test History (Lịch sử kiểm tra)
                test_score = None
                if persona == 'HighAchiever' or (persona == 'Average' and random.random() > 0.4):
                    # Logic điểm số
                    if persona == 'HighAchiever':
                        score = int(total_cards * random.uniform(0.9, 1.0))
                    else:
                        score = int(total_cards * random.uniform(0.5, 0.9))
                    
                    test_score = score
                    
                    # Insert TestHistory
                    # Lưu ý: Cấu trúc bảng bạn gửi không có cột TotalQuestions trong TestHistory 
                    # nhưng trong C# Model lại có. Để an toàn với DB hiện tại, ta insert các cột cơ bản.
                    cursor.execute("""
                        INSERT INTO TestHistory (StudentId, StudySetId, Score, TestDate, WrongTerms)
                        VALUES (?, ?, ?, DATEADD(hour, -?, GETDATE()), NULL)
                    """, (s_id, set_id, score, random.randint(1, 48)))

                # Insert StudentProgress
                cursor.execute("""
                    INSERT INTO StudentProgress (StudentId, StudySetId, MasteryPercentage, LastStudied, LastTestScore)
                    VALUES (?, ?, ?, GETDATE(), ?)
                """, (s_id, set_id, mastery_pct, test_score))
                
                progress_count += 1

        print(f"   -> Generated {progress_count} progress records.")

        conn.commit()
        print("\n✅ SEEDING COMPLETED SUCCESSFULLY!")
        print(f"   Password for all new users: {FIXED_PASSWORD_HASH} (Hash)")
        print("   (Lưu ý: Đây là chuỗi hash, khi đăng nhập hãy dùng mật khẩu tương ứng với hash này)")

    except Exception as e:
        print(f"\n❌ Error occurred: {e}")
        if conn:
            conn.rollback()
            print("   Transaction rolled back.")
    finally:
        if conn:
            conn.close()
            print("   Connection closed.")

if __name__ == "__main__":
    main()