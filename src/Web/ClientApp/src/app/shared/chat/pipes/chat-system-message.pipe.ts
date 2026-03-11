import { Pipe, PipeTransform } from '@angular/core';
import { ChatTranslationService } from '../services/chat-translation.service';

@Pipe({
    name: 'chatSystemMessage',
    standalone: true,
    pure: false // We want it to re-run when language changes
})
export class ChatSystemMessagePipe implements PipeTransform {
    constructor(private chatTranslationService: ChatTranslationService) { }

    transform(body: string, isSystemMessage: boolean = true): string {
        if (!isSystemMessage) return body;
        return this.chatTranslationService.getTranslationSync(body);
    }
}
