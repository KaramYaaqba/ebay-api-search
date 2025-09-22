window.playDing = function () {
    // Adjust the path as needed
    const audio = new Audio("../assets/ding.mp3");
    audio.play()
        .catch(err => console.warn("Audio playback failed:", err));
};