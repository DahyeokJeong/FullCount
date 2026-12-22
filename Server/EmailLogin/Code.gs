// Set MAIL_SECRET in Script Properties. Use a separate random value from OTP_SECRET.
function doPost(e) {
  const reply = value => ContentService.createTextOutput(value);
  try {
    if (!e.postData || e.postData.contents.length > 1024) return reply("ERROR");
    const {secret,email,code} = JSON.parse(e.postData.contents);
    const expected = PropertiesService.getScriptProperties().getProperty("MAIL_SECRET");
    if (!expected || expected.length < 32 || secret !== expected ||
        typeof email !== "string" || email.length > 254 ||
        !/^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}$/.test(email) ||
        typeof code !== "string" || !/^\d{6}$/.test(code)) return reply("ERROR");
    if (MailApp.getRemainingDailyQuota() < 1) return reply("ERROR");
    MailApp.sendEmail({
      to:email, name:"Full Count", subject:"[Full Count] 이메일 인증번호",
      body:"인증번호는 " + code + " 입니다. 5분 안에 게임에서 입력하세요.\n다른 사람과 공유하지 마세요. 직접 요청하지 않았다면 이 메일을 무시하세요."
    });
    return reply("OK");
  } catch (_) {
    return reply("ERROR");
  }
}
