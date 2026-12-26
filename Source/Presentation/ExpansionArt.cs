namespace RimDND;

internal sealed partial class DivineArt
{
    // Shared silhouettes with small overlaid motifs. Each branch paints into the
    // same 64-unit canvas and receives the original atlas bevel and outline.
    void PaintExpansion(int id){
        const int lime=0xb0df60,lilac=0xd9a8f5,ice=0xa5ebff,red=0xff7549;
        int tone=id switch{
            309 or 315 or 339 or 345 or 359 or 364 or 367 or 368 or 405 or 411 or 418 or 489 or 491 or 494=>lilac,
            346 or 356 or 361 or 410 or 412 or 416 or 523 or 529=>ice,
            551 or 552 or 556 or 561 or 564 or 347 or 348 or 350 or 357 or 363 or 401 or 402 or 487 or 522 or 525 or 531 or 538=>lime,
            550 or 554 or 557 or 558 or 353 or 358 or 403 or 404 or 409 or 414 or 417 or 454 or 480 or 483 or 532=>red,
            349 or 352 or 362 or 365 or 407 or 408 or 419 or 446 or 448 or 451 or 455 or 456 or 459 or 460=>Sky,
            >=480 and <=499 or >=300 and <=315=>Rose,
            >=520=>Mint,
            _=>Gold
        };
        void Twin(System.Action<int> stroke){stroke(-1);stroke(1);}
        void Halo(int y=32,int r=22){Ring(32,y,r,2,tone);Star(32,y-r,6);Star(32,y+r,4);}
        void Eye(int y=32){
            Shape(Ink,3,y,18,y-13,32,y-17,46,y-13,61,y,46,y+13,32,y+17,18,y+13);
            Shape(Light,7,y,20,y-10,32,y-13,44,y-10,57,y,44,y+10,32,y+13,20,y+10);
            Ring(32,y,12,12,tone);Ring(32,y,8,8,Ink);Star(35,y-4,5);
        }
        void Slash(){Shape(Ink,5,52,52,5,60,12,12,59);Shape(red,6,54,53,7,58,10,11,57);}
        void Crown(){Shape(Gold,14,10,25,17,32,4,39,17,50,10,46,24,18,24);Star(32,16,6);}
        void Shards(){Twin(s=>{
            Shape(tone,32+s*15,22,32+s*19,7,32+s*25,12);
            Shape(Light,32+s*22,27,32+s*29,19,32+s*29,25);
            Star(32+s*20,48,5,tone);
        });}
        void Rays(){
            for(int n=-1;n<=1;n++){
                int x=32+n*21;
                Shape(n==0?Light:tone,32,54,x-4,16+n*n*8,x,7+n*n*7,x+4,16+n*n*8);
                Star(x,13+n*n*7,6);
            }
            Star(32,49,12);
        }
        void Bolt(){Shape(Ink,31,4,55,4,37,25,54,24,10,61,21,39,8,43);
            Shape(tone,34,6,51,6,31,29,46,28,16,55,26,35,13,38);
            Shape(Light,36,8,46,8,24,30);}
        void Drop(int x,int y,int r){
            Ring(x,y,r,r,tone);
            Shape(tone,x-r,y-2,x,y-r*2,x+r,y-2);
            Ring(x-r/3,y-2,r/3,r/3,Light);
        }
        void Leaf(){
            Shape(tone,9,55,13,32,26,16,57,7,51,31,36,49,19,52);
            Shape(Ink,8,55,26,35,24,23,30,31,49,14,34,34,46,32,29,40,12,58);
            Shape(Light,16,33,27,18,47,12,26,24);
        }
        void FlameMark(){
            Shape(Flame,7,40,15,19,22,28,34,4,42,25,50,17,56,41,48,52,32,58,16,53);
            Shape(Gold,16,41,25,34,32,15,39,34,46,30,48,46,36,54,23,51);
            Shape(Light,26,47,32,31,39,46,35,53,29,53);
        }
        void Guard(){
            Shape(tone,9,14,32,6,55,14,51,39,42,51,32,59,22,51,13,39);
            Shape(Ink,14,17,32,11,50,17,46,37,40,47,32,53,24,47,18,37);
            Shape(Light,9,14,32,6,55,14,32,10);
        }
        void Sword(){
            Shape(Light,10,53,22,35,22,30,48,6,57,6,56,15,32,40,27,40,14,56);
            Shape(tone,27,36,56,7,55,15,31,39);
            Shape(Gold,11,26,18,27,37,46,37,53,29,49,14,34);
            Ring(12,52,5,5,Gold);
        }
        void Moon(){Ring(31,27,20,20,Light);Ring(39,20,17,17,Ink);Star(41,23,10,tone);}
        void Skull(){
            Ring(32,28,19,19,tone);
            Shape(tone,17,33,47,33,41,53,23,53);
            Twin(s=>{Ring(32+s*8,29,6,6,Ink);Shape(Ink,32+s*4,45,32+s*6,55,32+s*2,55);});
            Shape(Ink,32,35,36,41,28,41);
        }
        void Wave(){
            Shape(tone,4,48,14,32,22,15,34,9,49,13,57,23,45,20,37,25,39,33,55,42,60,53,40,48,25,55);
            Shape(Light,9,46,25,17,35,12,49,16,35,16,28,23);
            Shape(Ink,16,49,26,41,40,44,28,45);
        }
        void Sound(){Twin(s=>{
            for(int n=0;n<2;n++){
                int x=32+s*(14+8*n);
                Shape(tone,x,21-5*n,x+5*s,22-5*n,x+9*s,32,x+5*s,42+5*n,x,43+5*n,x+5*s,32);
            }
        });}
        void Paw(){Ring(32,42,12,12,tone);Twin(s=>{Ring(32+s*7,20,6,6,Light);Ring(32+s*19,30,5,5,tone);});}
        void Spire(){Shape(tone,32,5,48,28,32,57,16,28);Shape(Light,32,5,32,42,21,28);Shape(Ink,16,28,32,42,48,28,32,48);}
        void Book(){
            Twin(s=>{Shape(Gold,32,21,32+s*16,14,32+s*27,15,32+s*27,48,32+s*14,47,32,54);
                Shape(Ink,32+s*2,23,32+s*16,17,32+s*24,18,32+s*24,44,32+s*13,43,32+s*2,49);
                for(int k=0;k<3;k++)Shape(Light,32+s*5,27+7*k,32+s*21,22+7*k,32+s*21,25+7*k,32+s*5,30+7*k);
            });}
        switch(id){
            case 300:case 305:case 315:
                if(id==315)Sound();else Shards();
                Ring(32,32,17,17,tone);
                Twin(s=>Shape(Ink,32+s*3,28,32+s*13,22,32+s*11,30));
                if(id==315)Ring(32,40,7,7,Ink);
                else Shape(Ink,19,34,32,38,45,id==300?30:34,39,44,31,47,23,43);
                if(id==305)Star(48,13,8);
                break;
            case 301:case 359:case 405:case 482:case 491:Eye(34);
                if(id==491){Halo(34,21);Star(32,34,9,red);}
                else if(id==482){Shards();Slash();}
                else if(id==359){Wave();Star(48,12,9);}
                else{if(id==405)Shards();Shape(Light,30,4,39,6,32,44);}break;
            case 302:case 490:case 496:case 493:case 488:
                if(id==493 || id==488)Twin(s=>Spirit(32+16*s,32,Sky));
                Spirit(32,28,tone);
                if(id==302 || id==493)Crown();else if(id==490)Slash();else if(id==488)Halo();else Star(44,14,10);
                break;
            case 303:case 486:case 457:case 539:
                Sound();if(id==486)Bolt();else if(id==303)Spirit(32,28,Rose);else if(id==457)Star(32,32,16,Gold);else Book();break;
            case 304:case 312:case 323:case 326:case 332:case 453:case 541:
                if(id==312 || id==323)Wings();else if(id==332 || id==541)Halo();else if(id==453)Shards();
                Heart(32,34,16);
                if(id==326 || id==453)Cross(32,34,9,Light);else if(id==304 || id==541)Star(46,17,7);
                if(id==312)Crown();break;
            case 306:case 407:case 534:case 529:
                Moon();if(id==407)Shape(Sky,23,41,30,41,21,60,6,56);
                if(id==534)Eye(42);else if(id==529)Drop(43,48,7);else Star(13,48,8);break;
            case 307:case 308:case 311:case 418:case 489:case 367:case 368:case 351:case 411:case 532:
                if(id==418 || id==311 || id==411)Halo(32,25);
                if(id==308 || id==368 || id==418)Shards();
                Skull();
                if(id==489)Eye(28);else if(id==351)Sound();else if(id==532)Slash();
                else if(id==307)Star(44,16,8);else if(id==367)Bolt();else if(id==311)Crown();
                break;
            case 309:case 310:case 314:case 494:case 495:
                if(id==495){Shape(Gold,13,10,51,10,21,51,43,51,13,10,19,10,51,55,13,55,44,15,13,15);Star(32,32,6);break;}
                if(id==314)Shards();
                for(int i=0;i<3;i++){
                    int r=22-i*7,x=id==310?27+i*5:32;
                    if(id==494)Shape(i==1?Sky:Gold,x-r,32-r,x+r,32-r,x+r,32+r,x-r,32+r,x-r,32-r,x-r+4,36-r,x-r+4,28+r,x+r-4,28+r,x+r-4,36-r,x-r+4,36-r);
                    else Ring(x,32,r,3,i==1?Sky:tone);
                }
                if(id==314)Bolt();else Star(32,32,6);break;
            case 313:case 481:case 497:case 498:case 499:
                if(id==498)Paw();else if(id==499)Skull();else Spirit(32,26,tone);
                if(id==481)Halo(32,24);else if(id==313)Twin(s=>Shape(Light,32+s*15,11,32+s*19,11,32+s*19,54,32+s*15,54));else Crown();break;
            case 320:case 321:case 322:case 328:case 330:case 335:case 336:case 339:case 444:case 445:case 454:case 455:case 456:case 463:
                Guard();
                if(id==321)Sword();else if(id==328)Leaf();else if(id==330)Bolt();else if(id==335)Spire();
                else if(id==322)Cross(32,30,13,Light);else if(id==336)Drop(32,34,10);
                else if(id==339)Eye();else if(id==445)Slash();else if(id==454)FlameMark();
                else if(id==444)Spirit(32,27,Light);else if(id==463){Ring(32,30,11,3,Rose);Slash();}
                else{if(id>=455)Halo(32,25);Star(32,30,id==456?16:10);}
                break;
            case 324:case 325:case 334:case 442:case 443:case 452:case 459:case 460:case 492:
                Wings();if(id==324 || id==325 || id==492)Shape(Light,25,7,40,7,35,37,52,43,50,50,22,50);
                if(id==325 || id==460)Star(32,12,9);
                if(id==442)Bolt();else if(id==443)Leaf();else if(id==452)Crown();else if(id==459)Wave();
                else if(id==334)Star(32,37,13);else if(id==460)Spirit(32,29,Sky);else if(id==492)Sound();break;
            case 329:case 333:case 356:case 358:case 402:case 404:case 406:case 440:case 461:
                if(id==333 || id==440)Wings();if(id==358)FlameMark();if(id==402)Leaf();
                if(id==461)Ring(32,32,22,3,Gold);
                Sword();if(id==404)Drop(40,40,9);else if(id==406 || id==440)Star(38,25,16);
                else if(id==356)Star(19,16,11,Sky);else if(id==329)Star(46,13,9);break;
            case 346:case 349:case 362:case 365:case 408:case 419:case 345:
                if(id==365 || id==419)Sound();if(id==408 || id==419)Twin(s=>Ring(32+12*s,17,9,9,Sky));
                if(id==349)Guard();if(id==345)Halo();Bolt();
                if(id==346)Star(14,18,9,Sky);if(id==362)Star(47,37,7);break;
            case 347:case 348:case 357:case 363:case 401:case 523:case 531:
                if(id==363)Halo();else if(id==357)Sword();else if(id==401)Bolt();
                if(id==348 || id==347)Twin(s=>Drop(32+s*17,id==347?45:24,6));
                if(id==531)Skull();Drop(32,39,id==531?9:14);break;
            case 350:case 441:case 449:case 487:case 522:case 524:case 525:case 538:
                Leaf();if(id==350 || id==487)Sound();if(id==487)Spirit(32,27,Gold);
                if(id==441)Sword();if(id==524)Twin(s=>Ring(22+s*7,43,7,7,Ruby));
                if(id==525)Star(32,14,12);if(id==538)Star(45,42,9);if(id==449)Paw();break;
            case 353:case 403:case 409:case 414:case 417:
                if(id==414)Shards();if(id==417)Twin(s=>Drop(32+s*19,30,6));if(id==403)Wings();
                FlameMark();if(id==409)Eye(35);break;
            case 354:case 355:case 400:case 410:case 412:case 415:case 352:case 413:
                if(id==355 || id==412 || id==413)Halo();
                if(id==355 || id==415)Twin(s=>Ring(32+s*16,29,7,7,s==1?Sky:Rose));
                if(id==410 || id==412)Spire();if(id==413 || id==352)Star(32,32,23,Gold);
                if(id==400)Shards();if(id==354 || id==410 || id==415 || id==400)Rays();else Star(32,32,13);break;
            case 361:case 364:case 416:Wave();if(id==416)Shards();if(id==364)Skull();break;
            case 360:case 366:case 526:case 327:case 447:
                if(id==360 || id==366)Shards();Spire();
                if(id==366)Slash();if(id==327)Star(43,17,8);if(id==447)Sound();break;
            case 331:case 338:case 462:case 520:case 521:case 527:case 540:
                if(id==520 || id==540 || id==462)Book();else if(id==338)Heart(32,33,16);
                else if(id==527){Ring(21,21,12,5,Gold);Shape(Gold,29,24,55,50,48,56,40,49,45,46,24,30);}
                if(id==520)Cross(32,31,11,Mint);else if(id!=540)Star(32,27,id==331 || id==521?19:9);
                if(id==521 || id==462)Shards();if(id==331)Wings();break;
            case 337:case 446:case 448:case 451:case 458:case 484:case 528:case 530:case 533:case 535:case 536:
                if(id==337 || id==458 || id==535)Halo(32,24);
                if(id==446 || id==528 || id==530)Shards();
                Eye();
                if(id==337 || id==448 || id==484)Slash();
                if(id==451 || id==458 || id==530)Star(32,32,11);
                if(id==535)Crown();if(id==536)Star(45,13,7);if(id==533)Sound();
                if(id==528)Shape(Gold,32,32,45,55,19,55);break;
            case 537:Paw();Star(48,12,7);break;
            case 450:Ring(32,32,18,3,Light);Shards();Star(32,32,16,lime);break;
            case 480:case 483:case 542:case 543:case 544:
                if(id==480 || id==542)Skull();else if(id==544)Sound();else if(id==543)Halo();else Crown();
                if(id==480 || id==483)Cross(32,39,12,Ruby);else Slash();break;
            case 485:Rays();Ring(32,44,8,8,Rose);Star(32,44,6);break;
            case 500:Sound();Heart(32,33,12);Slash();break;
            case 501:Spire();Spirit(32,29,Bronze);Star(25,22,7);break;
            case 502:case 503:
                if(id==503)Halo(32,25);else Spire();
                Spirit(32,27,Sky);
                for(int x=12;x<55;x+=10)Shape(Light,x,12,x+3,12,x+3,51,x,51);
                break;
            case 504:Book();Moon();break;
            case 505:Moon();Halo(32,24);Slash();break;
            case 506:Halo();Skull();Star(32,32,18,red);break;
            case 507:case 508:case 509:case 510:case 511:case 512:
                if(id>=509)Twin(s=>Spirit(32+s*15,31,lilac));
                if(id==512)Halo(32,26);
                Spirit(32,26,id==510?Rose:Sky);
                if(id==508 || id==510)Slash();
                if(id==511 || id==507)Star(46,17,10);break;
            case 513:case 514:
                if(id==514)Shards();
                Wave();Eye(26);break;
            case 600:case 601:case 602:case 603:
                if(id==601)Twin(s=>Star(32+s*18,23,10,Sky));
                if(id==602 || id==603)Halo(32,25);
                if(id==603)FlameMark();else if(id==600)Ring(32,32,15,15,Gold);
                Star(32,id==601?42:32,id==602?24:15);break;
            case 604:case 605:case 606:
                for(int y=0;y<3;y++){
                    for(int x=0;x<3;x++){
                        int a=x*16+8+(y==1?3:0),b=y*12+15;
                        Shape(id==604?Bronze:id==605?Sky:lilac,a,b,a+14,b,a+14,b+10,a,b+10);
                        Shape(Light,a,b,a+10,b,a,b+3);
                    }
                }
                if(id==605)Star(35,21,11);if(id==606)Halo();break;
            case 550:case 551:case 553:case 564:
                if(id==550)FlameMark();if(id==564)Leaf();
                for(int n=-2;n<=2;n++){
                    int x=32+n*11;
                    if(id==553){Drop(x,n%2==0?23:39,5);Star(x,n%2==0?40:14,5);}
                    else{
                        int y=(n%2==0?14:24)+(id==550?12:0);
                        Shape(tone,x-5,52,x,y,x+5,52);
                        Shape(Light,x-5,52,x,y,x-2,49);
                    }
                }
                break;
            case 552:case 557:case 562:
                Twin(s=>Ring(32+14*s,31,13,13,tone));
                Ring(32,23,15,15,tone);
                if(id==552)Skull();else if(id==557)FlameMark();else{Bolt();Star(15,47,8);}
                break;
            case 554:case 558:
                Halo(32,25);FlameMark();
                if(id==558){Ring(32,35,13,12,Ink);Shape(Light,30,22,34,22,34,34,42,38,40,41,30,36);}
                break;
            case 555:Moon();Slash();break;
            case 556:Wings();Ring(32,31,11,11,Ink);Shape(Gold,26,22,38,22,36,45,32,54,28,45);
                for(int y=26;y<42;y+=6)Shape(Ink,26,y,38,y,38,y+3,26,y+3);break;
            case 559:Wings();Spirit(32,24,Light);Star(32,8,8);break;
            case 560:case 563:if(id==560)Shards();else Guard();Paw();break;
            case 561:Leaf();Spirit(32,29,Light);break;
            case 565:Spire();Wave();Slash();break;
            case 580:
                Shape(Gold,3,38,15,32,49,32,61,38,49,48,15,48);
                Shape(Light,5,38,16,34,48,34,59,38,48,42,16,42);
                Shape(Bronze,18,13,46,13,46,35,18,35);
                Shape(Gold,21,16,43,16,43,32,21,32);Star(32,24,10);break;
            case 581:Shape(Mint,8,54,28,32,16,21,46,8,25,21,43,34,27,54);Star(48,12,10);break;
            case 582:Book();Eye(26);break;
            case 583:Twin(s=>Ring(32+s*10,32,15,4,s>0?Gold:Mint));Heart(32,33,9);break;
            case 584:Guard();Eye();Slash();break;
            case 585:case 586:
                if(id==586)Twin(s=>Spirit(32+s*16,31,Sky));
                Spirit(32,25,tone);
                Shape(Light,17,18,32,24,47,18,42,31,32,28,22,31);
                Twin(s=>Ring(32+s*6,25,2,2,Ink));break;
            case 587:Twin(s=>Spirit(32+s*15,30,Gold));Ring(32,26,12,2,Mint);Star(32,26,8);break;
            case 588:Wave();Shape(Light,26,6,37,6,34,23,49,27,47,32,22,30);break;
            case 589:Spire();Halo();break;
            case 590:Moon();Spirit(32,34,lilac);break;
            case 591:Halo();Spirit(32,29,ice);break;
            case 592:Spire();Spirit(32,29,Gold);break;
            case 593:Sound();Star(32,32,15,Gold);Star(32,32,8);break;
            case 594:case 595:
                if(id==595)Halo(32,26);
                Shape(Gold,9,17,55,17,55,46,9,46);
                Shape(Ink,12,21,32,35,52,21,52,43,12,43);
                Shape(Light,13,20,51,20,32,31);break;
            case 596:Halo(32,25);Ring(32,32,17,3,Gold);Star(32,32,14);break;
            case 597:Skull();Cross(32,32,18,Gold);break;
            case 620:case 621:case 622:case 626:case 630:case 632:
                if(id==622)Sound();else if(id==621)Crown();else if(id==632)Halo(32,25);else if(id==626)Shards();
                if(id==630)Paw();else Eye(id==621?39:32);
                if(id==620 || id==630)Star(46,16,10);
                if(id==626)Star(32,31,10);break;
            case 623:Wings();Eye(32);break;
            case 624:Leaf();Eye(27);break;
            case 625:Moon();Eye(40);Star(35,25,10);break;
            case 627:Book();Star(43,26,14);break;
            case 628:Book();Crown();break;
            case 629:Leaf();Paw();Star(13,20,7);break;
            case 631:Spire();Eye(28);break;
            case 633:Sound();Skull();Star(39,26,6);break;
            case 640:Sound();Spirit(32,23,Gold);Star(32,44,8);break;
            case 641:case 643:case 687:
                if(id==641)Halo(32,25);if(id==687)Shards();
                Shape(Gold,7,32,32,9,57,32,50,32,50,52,14,52,14,32);
                Shape(Ink,19,32,32,20,45,32,45,48,19,48);
                if(id==687)Crown();else Star(32,36,10);break;
            case 642:Wings();Cross(32,25,16,Light);break;
            case 644:case 645:case 646:
                Halo(32,25);if(id==644)Spire();else Guard();if(id==645)Slash();else Star(32,30,10);break;
            case 647:Sound();Heart(32,31,11);break;
            case 648:Wave();Wings();break;
            case 650:case 651:
                if(id==651)Halo(32,25);Leaf();Star(27,40,10);break;
            case 652:Book();Wings();Star(32,25,13);break;
            case 653:case 680:case 686:
                Shape(Gold,10,22,54,22,54,51,10,51);
                Shape(Ink,14,26,50,26,50,47,14,47);
                if(id==680)Ring(32,22,12,4,Gold);
                if(id==653)Slash();else Star(32,36,10);break;
            case 654:Sound();Spire();Star(32,47,8);break;
            case 655:Sword();Sound();Star(45,17,9);break;
            case 656:Moon();Shape(Gold,21,28,26,28,33,43,26,59,20,56,27,43);break;
            case 670:case 671:
                if(id==671)Moon();else Halo();
                Shape(id==671?Sky:Gold,7,35,23,15,24,5,31,12,42,8,53,23,57,51,39,54,32,35,20,43,9,41);
                Shape(Ink,30,15,35,24,49,38,53,48,47,25);
                Ring(23,23,3,3,Ink);Star(42,40,7);break;
            case 672:Wings();Ring(32,32,12,12,Ruby);Shards();Star(32,29,8);break;
            case 673:Spire();Spirit(32,28,Gold);Star(38,19,8);break;
            case 674:Wings();Heart(32,35,12);Star(32,15,8);break;
            case 675:Halo(32,25);Spirit(32,27,lilac);Slash();break;
            case 681:Leaf();Shards();break;
            case 682:Sword();Spire();Star(32,27,8);break;
            case 683:Wave();Drop(42,21,9);break;
            case 684:Leaf();Cross(34,30,13,Light);break;
            case 685:Spire();Leaf();break;
            case 690:Paw();Heart(43,41,13);break;
            case 691:Wings();Paw();Star(32,17,9);break;
            case 692:Twin(s=>Spirit(32+s*14,24,Sky));Paw();break;
            case 693:Paw();Crown();Star(32,41,9);break;
            case 420:Wave();Sound();Star(48,12,8,Sky);break;
            case 421:Sound();Crown();Star(32,39,13,Gold);break;
            case 422:Skull();Twin(s=>Ring(32+s*23,46,5,4,Mint));break;
            case 423:FlameMark();Sword();break;
            case 424:Drop(18,21,12);Star(43,20,12,Gold);Wave();break;
            case 566:Wings();Halo(28,15);Star(32,28,12,Gold);break;
            case 567:Shards();Spirit(32,27,Gold);break;
            case 568:Wings();Leaf();Star(32,43,7);break;
            case 569:
                for(int k=0;k<4;k++)Shape(Sky,14+k*9,12-System.Math.Min(k,2)*3,20+k*9,12-System.Math.Min(k,2)*3,20+k*9,38,14+k*9,38);
                Shape(Sky,14,30,47,30,54,20,60,25,45,51,40,57,23,57,14,45);
                Star(31,39,10);break;
            case 570:Halo();Sword();Star(49,15,8,Sky);break;
            case 571:
                int[] spectrum={Rose,Gold,Mint,Sky,Light};
                for(int j=0;j<5;j++)Shape(spectrum[j],5+j*11,16,13+j*11,10,13+j*11,49,5+j*11,55);
                break;
            case 572:Twin(s=>{int x=32+s*14;Shape(Sky,x,4,x+12,22,x+4,22,x+4,46,x-4,46,x-4,22,x-12,22);});Wave();break;
            case 573:FlameMark();Twin(s=>Star(32+s*19,17,8,Rose));break;
            case 574:Halo();Star(32,32,13,Sky);Slash();break;
            case 660:Rays();Star(32,32,25,Gold);Star(32,32,14);Star(49,12,7);break;
            case 661:
                Ring(32,32,28,3,Gold);
                Shape(Sky,16,12,48,12,35,32,48,52,16,52,29,32);
                Shape(Ink,23,16,41,16,32,30);Shape(Gold,23,48,32,37,41,48);break;
            case 662:FlameMark();Eye(34);break;
            case 663:Leaf();Spirit(32,30,Light);Halo(24,16);break;
            case 664:Skull();Crown();Twin(s=>Star(32+s*20,48,7,Mint));break;
            case 694:Paw();Eye(26);break;
            case 695:Moon();Heart(37,42,15);break;
            case 700:Wings();Ring(32,32,24,3,Sky);Eye();Star(32,32,6,Gold);break;
            case 701:Guard();Shape(Light,13,32,32,14,51,32,44,32,44,46,36,46,36,35,28,35,28,46,20,46,20,32);break;
            case 702:Ring(32,32,27,4,Sky);Ring(32,32,19,4,Mint);Ring(32,32,11,3,Light);Star(32,32,6,Gold);break;
            case 703:Shape(Sky,4,24,28,8,38,26,14,42);Shape(Mint,26,38,50,22,60,40,36,56);Star(32,32,14,Gold);break;
            case 704:Book();Shape(Sky,20,13,46,24,27,34,44,44,40,49,16,33,31,24,20,20);break;
            case 705:Wave();Ring(22,19,10,4,Sky);Ring(41,13,6,3,Light);break;
            case 706:Shape(Mint,14,6,50,6,50,57,14,57);Shape(Ink,18,13,46,13,46,50,18,50);Spirit(32,28,Sky);break;
            case 707:Shape(Gold,20,8,44,8,40,20,54,32,48,56,16,56,10,32,24,20);Ring(32,37,16,16,Ink);Star(32,37,13,Mint);break;
            case 708:Shards();Twin(s=>Spirit(32+s*12,28,s<0?Sky:Light));break;
            case 709:
                Shape(Mint,10,54,16,34,9,18,21,25,27,10,34,22,47,26,59,34,52,45,40,41,32,44,26,54);
                Shape(Gold,24,24,10,5,30,18);Shape(Gold,32,18,39,4,41,22);
                Shape(Ink,36,27,49,31,40,36);Shape(Light,45,42,50,43,46,50);break;
            default:
                if(id>=607){
                    if(id%3==0)Shards();else if(id%3==1)Halo();
                    switch(id%11){
                        case 0:Book();break;
                        case 1:Spire();break;
                        case 2:Wave();break;
                        case 3:Eye();break;
                        case 4:Paw();break;
                        case 5:Leaf();break;
                        case 6:Spirit(32,26,Sky);break;
                        case 7:Wings();break;
                        case 8:Moon();break;
                        case 9:Guard();break;
                        default:Rays();break;
                    }
                    if(id%4==0)Star(43,17,8,Rose);else if(id%4==1)Crown();else if(id%4==2)Star(17,17,9,Gold);
                }
                else if(id is >=550 and <=579){Ring(32,40,19,3,tone);if(id%2==0)Wave();else Rays();}
                else{Book();Star(32,16,10,tone);}
                Star(15+id%5*8,47-id%3*5,6);
                break;
        }
    }
}
