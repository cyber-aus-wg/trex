package main

deny contains msg if {
	input.container.image == "latest"
	msg := "container image must be pinned"
}
