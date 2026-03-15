extends TextureProgressBar

var tween

# This code and progress bar information came from 
# Bytes 'n Sprites at https://www.youtube.com/watch?v=cAMvqny_Yww 

# Called when the node enters the scene tree for the first time.
func _ready() -> void:
	tween = get_tree().create_tween().set_loops()
	tween.tween_property(self, "radial_initial_angle", 360.0, 1.5).as_relative()

# ChatGpt gave me this because Godot detected an infinite loop
func _exit_tree():
	if tween:
		tween.kill()
