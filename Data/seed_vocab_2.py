import pyodbc
import random
from datetime import datetime, timedelta
import json

# ==========================================
# 1. CẤU HÌNH KẾT NỐI
# ==========================================
SERVER = "HEDI-SNOWY\\SQLEXPRESS"
DATABASE = "VocabularyDB"
DRIVER = "{ODBC Driver 17 for SQL Server}"
connection_string = (
    f"DRIVER={DRIVER};"
    f"SERVER={SERVER};"
    f"DATABASE={DATABASE};"
    f"Trusted_Connection=yes;"
)

# ==========================================
# 2. DỮ LIỆU TỪ VỰNG MẪU (TERM: TIẾNG ANH, DEFINITION: TIẾNG VIỆT)
# ==========================================
# Dành cho học sinh tiểu học: Chủ đề đơn giản, từ vựng cơ bản
VOCAB_DATA = {
    "Animals": [
        ("Dog", "Con chó, một loài động vật nuôi trong nhà."),
        ("Cat", "Con mèo, thường được nuôi làm thú cưng."),
        ("Bird", "Con chim, có cánh và biết bay."),
        ("Fish", "Con cá, sống dưới nước."),
        ("Elephant", "Con voi, động vật lớn nhất trên cạn."),
        ("Lion", "Con sư tử, vua của rừng xanh."),
        ("Monkey", "Con khỉ, thích leo trèo."),
        ("Rabbit", "Con thỏ, có tai dài."),
        ("Turtle", "Con rùa, di chuyển chậm."),
        ("Butterfly", "Con bướm, có cánh đẹp."),
    ],
    "Family": [
        ("Mother", "Mẹ, người sinh ra và chăm sóc con cái."),
        ("Father", "Bố, người trụ cột gia đình."),
        ("Brother", "Anh trai hoặc em trai."),
        ("Sister", "Chị gái hoặc em gái."),
        ("Grandmother", "Bà nội hoặc bà ngoại."),
        ("Grandfather", "Ông nội hoặc ông ngoại."),
        ("Uncle", "Chú hoặc bác trai."),
        ("Aunt", "Cô hoặc dì."),
        ("Cousin", "Anh em họ."),
        ("Family", "Gia đình, những người thân yêu."),
    ],
    "Colors": [
        ("Red", "Màu đỏ, như màu máu."),
        ("Blue", "Màu xanh dương, như màu trời."),
        ("Green", "Màu xanh lá, như màu lá cây."),
        ("Yellow", "Màu vàng, như màu nắng."),
        ("Black", "Màu đen, như màu đêm."),
        ("White", "Màu trắng, như màu tuyết."),
        ("Orange", "Màu cam, như màu quả cam."),
        ("Purple", "Màu tím, như màu hoa oải hương."),
        ("Pink", "Màu hồng, như màu hoa anh đào."),
        ("Brown", "Màu nâu, như màu đất."),
    ],
    "School": [
        ("Book", "Sách, dùng để đọc và học."),
        ("Pencil", "Bút chì, dùng để viết."),
        ("School", "Trường học, nơi học tập."),
        ("Teacher", "Giáo viên, người dạy học."),
        ("Student", "Học sinh, người học."),
        ("Classroom", "Lớp học, phòng học."),
        ("Desk", "Bàn học, nơi ngồi học."),
        ("Bag", "Cặp sách, dùng đựng sách vở."),
        ("Friend", "Bạn bè, người chơi cùng."),
        ("Learn", "Học, tiếp thu kiến thức."),
    ],
    "Food": [
        ("Apple", "Quả táo, trái cây màu đỏ."),
        ("Banana", "Quả chuối, trái cây cong."),
        ("Bread", "Bánh mì, thức ăn từ bột."),
        ("Milk", "Sữa, đồ uống từ bò."),
        ("Egg", "Trứng, thức ăn từ gà."),
        ("Rice", "Cơm, thức ăn chính của người Việt."),
        ("Water", "Nước, đồ uống cần thiết."),
        ("Cake", "Bánh ngọt, ăn trong sinh nhật."),
        ("Candy", "Kẹo, đồ ngọt nhỏ."),
        ("Fruit", "Trái cây, thực phẩm lành mạnh."),
    ]
}

# ==========================================
# 3. CÁC HÀM HỖ TRỢ
# ==========================================
def fetch_existing_teachers(cursor):
    # Lấy tất cả Teacher (không lấy Admin)
    cursor.execute("""
        SELECT u.Id, u.FullName
        FROM AspNetUsers u
        JOIN AspNetUserRoles ur ON u.Id = ur.UserId
        JOIN AspNetRoles r ON ur.RoleId = r.Id
        WHERE r.NormalizedName = 'TEACHER'
    """)
    return cursor.fetchall()  # List of (Id, FullName)

def fetch_classes_for_teacher(cursor, teacher_id):
    # Lấy classes mà teacher được assign (TeacherId = teacher_id)
    cursor.execute("""
        SELECT Id, ClassName
        FROM Classes
        WHERE TeacherId = ? AND IsDeleted = 0
    """, (teacher_id,))
    return cursor.fetchall()  # List of (Id, ClassName)

def fetch_students_in_class(cursor, class_id):
    # Lấy students trong class (ClassId = class_id)
    cursor.execute("""
        SELECT Id, FullName
        FROM AspNetUsers
        WHERE ClassId = ? AND IsDeleted = 0
    """, (class_id,))
    return cursor.fetchall()  # List of (Id, FullName)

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

        # 1. Lấy danh sách Teacher hiện có
        print("👤 Fetching existing Teachers...")
        teachers = fetch_existing_teachers(cursor)
        if not teachers:
            print("❌ No Teachers found in DB. Please ensure DataSeeder has run or add some manually.")
            return
        print(f" -> Found {len(teachers)} teachers.")

        # 2. Tạo StudySets cho từng Teacher
        print("📚 Creating Study Sets & Flashcards...")
        study_sets = []  # To track created sets: {'id': set_id, 'creator_id': teacher_id, 'card_ids': [f_id1, ...]}
        
        for t_id, t_name in teachers:
            # Mỗi teacher tạo 2-4 bộ
            num_sets = random.randint(2, 4)
            for _ in range(num_sets):
                # Chọn ngẫu nhiên chủ đề
                topic_name = random.choice(list(VOCAB_DATA.keys()))
                title = f"{topic_name} Vocabulary for Beginners"
                
                # Check if set already exists for this teacher with same title
                cursor.execute("""
                    SELECT Id FROM StudySets WHERE Title = ? AND CreatorId = ? AND IsDeleted = 0
                """, (title, t_id))
                existing = cursor.fetchone()
                if existing:
                    set_id = existing[0]
                else:
                    # Insert StudySet
                    cursor.execute("""
                        INSERT INTO StudySets (Title, CreatorId, IsDeleted)
                        OUTPUT INSERTED.Id
                        VALUES (?, ?, 0)
                    """, (title, t_id))
                    set_id = cursor.fetchone()[0]
                
                # Thêm Flashcards (6-10 thẻ ngẫu nhiên từ chủ đề)
                cards_data = VOCAB_DATA[topic_name]
                selected_cards = random.sample(cards_data, k=random.randint(6, min(10, len(cards_data))))
                
                flashcard_ids = []
                for term, definition in selected_cards:
                    # Check if flashcard exists in this set
                    cursor.execute("""
                        SELECT Id FROM Flashcards WHERE Term = ? AND StudySetId = ? AND IsDeleted = 0
                    """, (term, set_id))
                    existing_card = cursor.fetchone()
                    if existing_card:
                        f_id = existing_card[0]
                    else:
                        cursor.execute("""
                            INSERT INTO Flashcards (Term, Definition, StudySetId, IsDeleted)
                            OUTPUT INSERTED.Id
                            VALUES (?, ?, ?, 0)
                        """, (term, definition, set_id))
                        f_id = cursor.fetchone()[0]
                    flashcard_ids.append(f_id)
                
                study_sets.append({'id': set_id, 'creator_id': t_id, 'card_ids': flashcard_ids})
        
        print(f" -> Created/Updated {len(study_sets)} study sets.")

        # 3. Assign StudySets vào Classes (Chỉ assign cho classes của teacher đó)
        print("🔗 Assigning Sets to Classes...")
        assignments = 0
        for s in study_sets:
            t_id = s['creator_id']
            classes = fetch_classes_for_teacher(cursor, t_id)
            if not classes:
                print(f"   ⚠️ Teacher {t_id} has no assigned classes. Skipping assignment.")
                continue
            
            # Assign bộ này vào 1-2 classes ngẫu nhiên của teacher
            assign_to = random.sample(classes, k=random.randint(1, min(2, len(classes))))
            for c_id, c_name in assign_to:
                # Kiểm tra không trùng
                cursor.execute("SELECT COUNT(*) FROM ClassStudySets WHERE ClassId=? AND StudySetId=?", (c_id, s['id']))
                if cursor.fetchone()[0] == 0:
                    cursor.execute("INSERT INTO ClassStudySets (ClassId, StudySetId) VALUES (?, ?)", (c_id, s['id']))
                    assignments += 1
        
        print(f" -> Made {assignments} new assignments (ensuring teacher-class constraints).")

        # 4. Giả lập học tập cho Students (dựa trên assignments của class họ)
        print("🚀 Simulating Student Learning Activities...")
        progress_count = 0
        mastery_count = 0
        test_count = 0
        match_count = 0
        
        for t_id, t_name in teachers:
            classes = fetch_classes_for_teacher(cursor, t_id)
            for c_id, c_name in classes:
                students = fetch_students_in_class(cursor, c_id)
                if not students:
                    continue
                
                # Lấy các StudySet assigned cho class này
                cursor.execute("SELECT StudySetId FROM ClassStudySets WHERE ClassId=?", (c_id,))
                set_ids = [row[0] for row in cursor.fetchall()]
                
                for s_id in set_ids:
                    # Lấy flashcards của set
                    cursor.execute("SELECT Id FROM Flashcards WHERE StudySetId=? AND IsDeleted=0", (s_id,))
                    card_ids = [row[0] for row in cursor.fetchall()]
                    total_cards = len(card_ids)
                    if total_cards == 0:
                        continue
                    
                    for stu_id, stu_name in students:
                        # Random skip some (not all students learn all sets)
                        if random.random() > 0.8:  # 20% skip
                            continue
                        
                        # Persona: High, Average, Low performer
                        persona = random.choices(['High', 'Average', 'Low'], weights=[30, 50, 20])[0]
                        
                        # Tạo FlashcardMastery cho từng card
                        mastered_count = 0
                        for f_id in card_ids:
                            # Check if exists
                            cursor.execute("""
                                SELECT COUNT(*) FROM FlashcardMastery 
                                WHERE StudentId = ? AND FlashcardId = ?
                            """, (stu_id, f_id))
                            if cursor.fetchone()[0] > 0:
                                continue  # Skip if exists
                            
                            if persona == 'High':
                                state = 2  # Mastered
                                streak = random.randint(3, 5)
                                missed = random.randint(0, 1)
                                wrong = 0
                            elif persona == 'Average':
                                state = random.choices([2, 1, 0], weights=[50, 30, 20])[0]
                                streak = random.randint(1, 3) if state > 0 else 0
                                missed = random.randint(1, 3) if state < 2 else 0
                                wrong = random.randint(0, 2)
                            else:  # Low
                                state = random.choices([1, 0], weights=[40, 60])[0]
                                streak = random.randint(0, 1)
                                missed = random.randint(2, 5)
                                wrong = random.randint(1, 4)
                            
                            if state == 2:
                                mastered_count += 1
                            
                            last_reviewed = datetime.now() - timedelta(days=random.randint(0, 30))
                            cursor.execute("""
                                INSERT INTO FlashcardMastery (StudentId, FlashcardId, MasteryState, CorrectStreak, 
                                                              LastReviewed, MissedCount, WrongCount)
                                VALUES (?, ?, ?, ?, ?, ?, ?)
                            """, (stu_id, f_id, state, streak, last_reviewed, missed, wrong))
                            mastery_count += 1
                        
                        if mastered_count == 0 and total_cards > 0:
                            continue  # Skip progress if no mastery
                        
                        # Check if StudentProgress exists
                        cursor.execute("""
                            SELECT COUNT(*) FROM StudentProgress 
                            WHERE StudentId = ? AND StudySetId = ?
                        """, (stu_id, s_id))
                        if cursor.fetchone()[0] > 0:
                            continue
                        
                        # StudentProgress
                        mastery_pct = round((mastered_count / total_cards) * 100, 1) if total_cards > 0 else 0.0
                        last_studied = datetime.now() - timedelta(days=random.randint(0, 7))
                        last_test_score = None
                        
                        if random.random() > 0.3:  # 70% have taken test
                            if persona == 'High':
                                score = random.randint(90, 100)
                            elif persona == 'Average':
                                score = random.randint(60, 89)
                            else:
                                score = random.randint(0, 59)
                            last_test_score = score
                            
                            # TestHistory - allow multiple, no check
                            test_date = last_studied - timedelta(hours=random.randint(1, 24))
                            wrong_terms = json.dumps(random.sample(card_ids, k=random.randint(0, total_cards // 2))) if score < 100 else None
                            time_taken = round(random.uniform(5.0, 30.0), 1)  # minutes
                            cursor.execute("""
                                INSERT INTO TestHistory (StudentId, StudySetId, Score, TestDate, WrongTerms, TotalQuestions, TimeTaken)
                                VALUES (?, ?, ?, ?, ?, ?, ?)
                            """, (stu_id, s_id, score, test_date, wrong_terms, total_cards, time_taken))
                            test_count += 1
                        
                        cursor.execute("""
                            INSERT INTO StudentProgress (StudentId, StudySetId, MasteryPercentage, LastStudied, LastTestScore)
                            VALUES (?, ?, ?, ?, ?)
                        """, (stu_id, s_id, mastery_pct, last_studied, last_test_score))
                        progress_count += 1
                        
                        # MatchGameRecords (optional, 50% chance) - allow multiple
                        if random.random() > 0.5:
                            time_taken = round(random.uniform(30.0, 120.0), 1)  # seconds
                            difficulty = random.randint(1, 3)
                            played_at = last_studied - timedelta(days=random.randint(0, 3))
                            cursor.execute("""
                                INSERT INTO MatchGameRecords (StudentId, StudySetId, TimeTaken, DifficultyLevel, PlayedAt)
                                VALUES (?, ?, ?, ?, ?)
                            """, (stu_id, s_id, time_taken, difficulty, played_at))
                            match_count += 1
        
        print(f" -> Generated: {progress_count} Progress | {mastery_count} Mastery | {test_count} Tests | {match_count} Matches.")

        conn.commit()
        print("\n✅ SEEDING COMPLETED SUCCESSFULLY!")

    except Exception as e:
        print(f"\n❌ Error occurred: {e}")
        if conn:
            conn.rollback()
            print(" Transaction rolled back.")
    finally:
        if conn:
            conn.close()
            print(" Connection closed.")

if __name__ == "__main__":
    main()