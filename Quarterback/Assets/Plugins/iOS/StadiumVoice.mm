#import <AVFoundation/AVFoundation.h>

extern "C" void StadiumCall(const char *line)
{
    static AVSpeechSynthesizer *speaker;
    if (!speaker) speaker = [[AVSpeechSynthesizer alloc] init];
    [speaker stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
    AVSpeechUtterance *call = [AVSpeechUtterance speechUtteranceWithString:[NSString stringWithUTF8String:line]];
    call.voice = [AVSpeechSynthesisVoice voiceWithLanguage:@"en-US"];
    call.rate = 0.53;
    call.pitchMultiplier = 0.88;
    [speaker speakUtterance:call];
}
