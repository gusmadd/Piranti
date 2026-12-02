const int pinPot = A0;
const int pinButton = 2;
const int pinBuzzer = 8;

int statusButtonSebelumnya = HIGH;
int kekuatanSebelumnya = -1;
unsigned long waktuDebounceTerakhir = 0;
const unsigned long delayDebounce = 50;

void setup() {
  Serial.begin(9600);
  pinMode(pinButton, INPUT_PULLUP);
  pinMode(pinBuzzer, OUTPUT);
}

void loop() {
  int nilaiMentahPot = analogRead(pinPot);
  int kekuatanLompat = map(nilaiMentahPot, 0, 1023, 1, 100);

  if (abs(kekuatanLompat - kekuatanSebelumnya) >= 2) {
    Serial.print("POWER:");
    Serial.println(kekuatanLompat);
    kekuatanSebelumnya = kekuatanLompat;
  }

  int pembacaanButton = digitalRead(pinButton);
  if (pembacaanButton == LOW && statusButtonSebelumnya == HIGH) {
    if (millis() - waktuDebounceTerakhir > delayDebounce) {
      Serial.print("JUMP:");
      Serial.println(kekuatanLompat);
      waktuDebounceTerakhir = millis();
    }
  }
  statusButtonSebelumnya = pembacaanButton;

  if (Serial.available() > 0) {
    char dataMasuk = Serial.read();
    if (dataMasuk == '1') {
      tone(pinBuzzer, 400, 300);
    }
  }
}