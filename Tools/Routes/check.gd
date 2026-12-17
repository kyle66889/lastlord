extends Node
# Verify the Unity route samples fit the portrait field and merge at the gate.
func _ready():
    var data = FileAccess.open("res://routes.csv", FileAccess.READ)
    var report = FileAccess.open("res://result.txt", FileAccess.WRITE)
    var distance = 0.0
    var previous = Vector2.ZERO
    var count = 0
    while not data.eof_reached():
        var row = data.get_csv_line()
        if row.size() < 4: continue
        var p = Vector2(float(row[2]), float(row[3]))
        if abs(p.x) > 4.5 or (p.y <= -7.85 and abs(p.x) > 0.5):
            report.store_line("OUTSIDE")
            get_tree().quit(1)
            return
        if p.y == 9.0:
            count += 1
            distance = 0
        else:
            distance += previous.distance_to(p)
        previous = p
        if p.y == -8.0:
            report.store_line("stage %d lane %d length %.2f" % [int(row[0]),int(row[1]),distance])
    report.store_line("PASS" if count == 3 else "FAIL")
    report.close()
    get_tree().quit()
