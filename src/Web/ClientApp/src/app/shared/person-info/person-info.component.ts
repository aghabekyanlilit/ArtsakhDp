import {Component} from '@angular/core';
import {TranslatePipe} from "@ngx-translate/core";
import {FileViewComponent} from "../file-view/file-view.component";
import {MatDivider} from "@angular/material/divider";
import {MatIcon} from "@angular/material/icon";

@Component({
  selector: 'app-person-info',
  standalone: true,
  imports: [
    TranslatePipe,
    FileViewComponent,
    MatDivider,
    MatIcon
  ],
  templateUrl: './person-info.component.html',
  styleUrl: './person-info.component.scss'
})
export class PersonInfoComponent {
  const
  personData = {
    name: 'John',
    surname: 'Doe',
    patronymic: 'Michael',
    birthdate: '1990-01-01',
    passport: 'AB1234567',
    birthCertificate: 'BC789456123',
    identityDocumentNumber: 'ID987654321',
    documentIssueDate: '2010-05-10',
    documentExpiryDate: '2030-05-10',
    documentIssuer: 'Ministry of Internal Affairs',
    gender: 'male',
    residentialAddress: '123 Main St, Yerevan',
    registrationAddress: '456 Registry St, Stepanakert',
    addressNotMatch: true,
    birthplace: 'Stepanakert, Artsakh',
    additionalData: 'Allergic to penicillin',
    education: 'Higher',
    degree: 'Bachelor',
    profession: 'Engineer',
    occupation: 'Software Developer',
    studyInstitution: 'Yerevan State University',
    healthCondition: 'Good',
    dependentsCount: 2,
    isWillingToReturnToHomeland: true,
    returnToHomelandComment: 'Once the situation stabilizes',
    needsFinancialAssistance: true,
    financialAssistanceNeedComment: 'Need help with housing',
    isWillingToProvideFinancialAssistance: false,
    financialAssistanceOfferComment: '',
    hasPropertyInArtsakh: true,
    files: [
      {
        id: '',
        path: '',
        copyPath: '',
        fileSize: 1024,
        extenstion: '',
        filename: 'testname.pdf'
      }
    ],
  };
}
